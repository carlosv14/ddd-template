#!/usr/bin/env bash
# Verifies the template end to end: generates each option combination from an isolated template hive
# and runs the AGENTS.md Definition of Done on the output, or runs it on the raw repository itself.
#
# Usage:
#   eng/verify-template.sh [options] <target>...
#
# Targets:
#   all            The raw repository and every combination.
#   combinations   Every combination.
#   raw            The Definition of Done on the repository itself (no template engine involved).
#   <name>         One combination from the list below (see --list).
#
# Options:
#   --list         Print the combination names and their `dotnet new` arguments.
#   --list-json    Print every target (raw and the combinations) as a JSON array, for a CI matrix.
#   --work-dir D   Put the snapshot, hive and outputs in D (default: a new temp directory).
#   --keep         Keep the work directory even when everything passes (it is always kept on failure).
#   --isolate-nuget
#                  Write a nuget.org-only NuGet.config at the work directory root, so feeds from this
#                  machine's user config cannot break restore. Only for local runs on machines with
#                  private feeds: it hides a template that fails to isolate its own package sources.
#   -h, --help     Show this help.
#
# Environment:
#   TEMPLATE_TEST_NAME      Project name passed to `dotnet new -n` (default: Contoso.Orders).
#   E2E_POSTGRES_IMAGE      Image for the throwaway E2E database (default: postgres:17-alpine).
#
# Requires dotnet, node, npm, git and tar; Docker for PostgreSQL combinations. Compatible with
# bash 3.2 and BSD tools (macOS) as well as Linux.

set -uo pipefail

SCRIPT_DIR="$(cd "$(dirname "$0")" && pwd)"
REPO_ROOT="$(cd "$SCRIPT_DIR/.." && pwd)"
TEMPLATE_JSON="$REPO_ROOT/.template.config/template.json"
PROJECT_NAME="${TEMPLATE_TEST_NAME:-Contoso.Orders}"
POSTGRES_IMAGE="${E2E_POSTGRES_IMAGE:-postgres:17-alpine}"

# The single list of combinations: a name, then the `dotnet new` template arguments.
# Exactly one combination sets --includeAgentDocs true; it checks the agent docs exist without running
# their post-action. Every other combination leaves them out to keep the output (and the run) lean.
combinations() {
  cat <<'EOF'
api-sqlite            --host api --db sqlite --includeE2e false --includeAgentDocs true
api-sqlite-e2e        --host api --db sqlite --includeE2e true --includeAgentDocs false
api-postgres          --host api --db postgres --includeE2e false --includeAgentDocs false
api-postgres-e2e      --host api --db postgres --includeE2e true --includeAgentDocs false
blazor-sqlite         --host blazor --db sqlite --includeE2e auto --includeAgentDocs false
blazor-sqlite-no-e2e  --host blazor --db sqlite --includeE2e false --includeAgentDocs false
blazor-postgres       --host blazor --db postgres --includeE2e auto --includeAgentDocs false
react-sqlite-pwa      --host react --db sqlite --pwa true --includeAgentDocs false
react-sqlite-no-pwa   --host react --db sqlite --pwa false --includeAgentDocs false
react-postgres-pwa    --host react --db postgres --pwa true --includeAgentDocs false
react-postgres-no-pwa --host react --db postgres --pwa false --includeAgentDocs false
EOF
}

usage() {
  sed -n '2,/^$/p' "$0" | sed -n 's/^# \{0,1\}//p'
}

combination_names() {
  combinations | awk '{ print $1 }'
}

combination_args() {
  combinations | awk -v name="$1" '$1 == name { $1 = ""; sub(/^ +/, ""); print; found = 1 } END { exit found ? 0 : 1 }'
}

# The value that follows <option> in an argument string, or empty.
arg_value() {
  printf '%s\n' "$2" | awk -v option="$1" '{ for (i = 1; i < NF; i++) if ($i == option) { print $(i + 1); exit } }'
}

json_string_field() {
  sed -n "s/^[[:space:]]*\"$1\"[[:space:]]*:[[:space:]]*\"\\([^\"]*\\)\".*/\\1/p" "$TEMPLATE_JSON" | head -n 1
}

# --- Output and results ---------------------------------------------------------------------------

CURRENT_TARGET=""
RESULTS_FILE=""
TAB="$(printf '\t')"

group_start() {
  if [ -n "${GITHUB_ACTIONS:-}" ]; then
    echo "::group::$1"
  else
    printf '\n==> %s\n' "$1"
  fi
}

group_end() {
  if [ -n "${GITHUB_ACTIONS:-}" ]; then
    echo "::endgroup::"
  fi
}

record() {
  printf '%s\t%s\t%s\n' "$CURRENT_TARGET" "$1" "$2" >>"$RESULTS_FILE"
  if [ "$1" = "FAIL" ] && [ -n "${GITHUB_ACTIONS:-}" ]; then
    echo "::error title=$CURRENT_TARGET::$2"
  fi
}

# run_step <label> <dir> <command>...: runs the command in <dir> and records the outcome.
run_step() {
  local label="$1" dir="$2" status
  shift 2
  group_start "$CURRENT_TARGET: $label"
  (cd "$dir" && "$@")
  status=$?
  group_end
  if [ "$status" -eq 0 ]; then
    record PASS "$label"
  else
    record FAIL "$label (exit $status)"
    echo "FAILED: $CURRENT_TARGET: $label (exit $status)" >&2
  fi
  return "$status"
}

skip_step() {
  record SKIP "$1"
}

# --- Cleanup ---------------------------------------------------------------------------------------

WORK_DIR=""
WORK_DIR_CREATED=0
KEEP=0
ISOLATE_NUGET=0
STARTED_CONTAINERS=""

cleanup() {
  local container
  for container in $STARTED_CONTAINERS; do
    docker rm -f "$container" >/dev/null 2>&1 || true
  done
  STARTED_CONTAINERS=""
}

on_exit() {
  local status=$?
  cleanup
  if [ -n "$WORK_DIR" ] && [ -d "$WORK_DIR" ]; then
    if [ "$KEEP" -eq 0 ] && [ "$status" -eq 0 ] && [ "$WORK_DIR_CREATED" -eq 1 ]; then
      rm -rf "$WORK_DIR"
    else
      echo "Work directory kept: $WORK_DIR"
    fi
  fi
}

trap on_exit EXIT
trap 'exit 130' INT
trap 'exit 143' TERM

# --- Throwaway PostgreSQL for E2E runs --------------------------------------------------------------

E2E_CONNECTION_STRING=""

start_postgres() {
  local name password port attempt
  name="template-verify-pg-$$-$RANDOM"
  password="e2e-$RANDOM$RANDOM"
  docker run -d --rm --name "$name" -e POSTGRES_PASSWORD="$password" -p 127.0.0.1::5432 "$POSTGRES_IMAGE" >/dev/null || return 1
  STARTED_CONTAINERS="$STARTED_CONTAINERS $name"
  port="$(docker port "$name" 5432/tcp | head -n 1 | sed 's/.*://')"
  [ -n "$port" ] || return 1
  # TCP readiness: the image's init phase only listens on the Unix socket, so this waits past it.
  attempt=0
  until docker exec "$name" pg_isready -h 127.0.0.1 -U postgres >/dev/null 2>&1; do
    attempt=$((attempt + 1))
    if [ "$attempt" -ge 60 ]; then
      echo "PostgreSQL did not become ready." >&2
      return 1
    fi
    sleep 1
  done
  E2E_CONNECTION_STRING="Host=127.0.0.1;Port=$port;Database=postgres;Username=postgres;Password=$password"
  echo "Started $name ($POSTGRES_IMAGE) on 127.0.0.1:$port"
}

# --- Checks ----------------------------------------------------------------------------------------

check_vulnerable_packages() {
  local output status
  output="$(dotnet list package --vulnerable --include-transitive 2>&1)"
  status=$?
  printf '%s\n' "$output"
  if [ "$status" -ne 0 ]; then
    return "$status"
  fi
  # Clean output says "has no vulnerable packages". NU1900 means the vulnerability data could not be read.
  if printf '%s\n' "$output" | grep -E -q 'has the following vulnerable packages|NU190[0-9]|(^|[[:space:]])error[[:space:]:]'; then
    echo "Vulnerable packages were reported, or the vulnerability data could not be read." >&2
    return 1
  fi
}

check_no_template_machinery() {
  local dir="$1" source_name="$2" found=0 matches
  matches="$(grep -rIn -E '#(if|elif|elseif) \(|(//|<!--)#(if|elif|elseif|else|endif)|^[[:space:]]*#(else|endif)[[:space:]]*$' . 2>/dev/null)"
  if [ -n "$matches" ]; then
    echo "Template conditional markers left in the output:"
    printf '%s\n' "$matches"
    found=1
  fi
  # Every GUID a template symbol "replaces" is a placeholder that must not survive generation.
  local guid
  for guid in $(sed -n 's/.*"replaces":[[:space:]]*"\([0-9A-Fa-f]\{8\}-[0-9A-Fa-f]\{4\}-[0-9A-Fa-f]\{4\}-[0-9A-Fa-f]\{4\}-[0-9A-Fa-f]\{12\}\)".*/\1/p' "$TEMPLATE_JSON"); do
    matches="$(grep -rIn -F "$guid" . 2>/dev/null)"
    if [ -n "$matches" ]; then
      echo "Placeholder GUID $guid left in the output:"
      printf '%s\n' "$matches"
      found=1
    fi
  done
  matches="$(grep -rIni -F "$source_name" . 2>/dev/null)"
  if [ -n "$matches" ]; then
    echo "Source name '$source_name' left in file contents (case-insensitive):"
    printf '%s\n' "$matches"
    found=1
  fi
  matches="$(find . -iname "*$source_name*" 2>/dev/null)"
  if [ -n "$matches" ]; then
    echo "Source name '$source_name' left in file or directory names:"
    printf '%s\n' "$matches"
    found=1
  fi
  # Local machine folders in the template directory (tool configs, caches) must never reach a generated solution.
  matches="$(find . \( -name .op -o -name .nuget -o -name .local -o -name Library -o -name .claude -o -name .idea \
    -o -name .vs \) -not -path '*/node_modules/*' 2>/dev/null)"
  if [ -n "$matches" ]; then
    echo "Local machine folders left in the output:"
    printf '%s\n' "$matches"
    found=1
  fi
  [ "$found" -eq 0 ] && echo "No template machinery found in $dir"
  return "$found"
}

check_agent_docs() {
  local expected="$1" path missing=0
  for path in AGENTS.md scripts/sync-skills.sh; do
    if [ "$expected" = "true" ] && [ ! -f "$path" ]; then
      echo "Expected $path, which is missing."
      missing=1
    elif [ "$expected" != "true" ] && [ -e "$path" ]; then
      echo "Expected no $path, but it exists."
      missing=1
    fi
  done
  if [ -e .agents ]; then
    echo "The agent skills post-action ran although scripts were not allowed."
    missing=1
  fi
  [ "$missing" -eq 0 ] && echo "Agent docs are as expected (includeAgentDocs=$expected)."
  return "$missing"
}

# Exit code 105 is `dotnet new` reporting a post-action it was not allowed to run (--allow-scripts no).
generate() {
  local out="$1" args="$2" log status
  log="$WORK_DIR/logs/$CURRENT_TARGET-generate.log"
  # shellcheck disable=SC2086 # The combination arguments are deliberately word-split.
  dotnet new "$TEMPLATE_SHORT_NAME" --debug:custom-hive "$HIVE_DIR" -n "$PROJECT_NAME" -o "$out" \
    --allow-scripts no --no-update-check $args >"$log" 2>&1
  status=$?
  cat "$log"
  if [ "$status" -eq 105 ] && grep -q 'post action is not allowed' "$log"; then
    status=0
  fi
  return "$status"
}

has_npm_script() {
  node -e 'const s = require(process.argv[1]).scripts || {}; process.exit(s[process.argv[2]] ? 0 : 1);' "$1/package.json" "$2"
}

has_playwright_config() {
  local file
  for file in "$1"/playwright.config.*; do
    [ -f "$file" ] && return 0
  done
  return 1
}

npm_install() {
  if [ -f package-lock.json ]; then
    npm ci --no-audit --no-fund
  else
    npm install --no-audit --no-fund
  fi
}

run_e2e() {
  local script="$1"
  if [ -n "$E2E_CONNECTION_STRING" ]; then
    # CI=1 applies each Playwright config's CI behavior, including never reusing a server already on its port.
    env CI=1 ConnectionStrings__DefaultConnection="$E2E_CONNECTION_STRING" npm run "$script"
  else
    env CI=1 npm run "$script"
  fi
}

# verify_npm_project <root> <dir> <mode>: mode "dependencies" installs and audits; "full" also lints,
# type-checks, builds and runs the Playwright suite.
verify_npm_project() {
  local root="$1" dir="$2" mode="$3" rel script e2e_script="" pw_args install_label
  rel="${dir#"$root"/}"
  [ "$rel" = "$dir" ] && rel="."

  install_label="npm ci"
  if [ ! -f "$dir/package-lock.json" ]; then
    record FAIL "$rel: package-lock.json is missing, so npm ci cannot run"
    install_label="npm install (no lockfile)"
  fi
  if ! run_step "$rel: $install_label" "$dir" npm_install; then
    skip_step "$rel: remaining npm steps (install failed)"
    return
  fi

  run_step "$rel: npm audit" "$dir" npm audit
  [ "$mode" = "full" ] || return

  for script in lint typecheck build; do
    if has_npm_script "$dir" "$script"; then
      run_step "$rel: npm run $script" "$dir" npm run "$script"
    fi
  done
  has_playwright_config "$dir" || return
  if has_npm_script "$dir" "test:e2e"; then
    e2e_script="test:e2e"
  elif has_npm_script "$dir" "test"; then
    e2e_script="test"
  else
    record FAIL "$rel: has a Playwright config but no test:e2e or test npm script"
    return
  fi

  pw_args="install"
  if [ "$(uname -s)" = "Linux" ] && [ -n "${CI:-}" ]; then
    pw_args="install --with-deps"
  fi
  # shellcheck disable=SC2086
  if ! run_step "$rel: playwright $pw_args" "$dir" npx --no-install playwright $pw_args; then
    skip_step "$rel: npm run $e2e_script (browser install failed)"
    return
  fi
  run_step "$rel: npm run $e2e_script" "$dir" run_e2e "$e2e_script"
}

npm_projects() {
  find "$1" -name package.json -not -path '*/node_modules/*' -not -path '*/bin/*' -not -path '*/obj/*' | sort | while IFS= read -r file; do
    dirname "$file"
  done
}

verify_dotnet() {
  local dir="$1"
  if run_step "dotnet build -warnaserror" "$dir" dotnet build -warnaserror; then
    run_step "dotnet test" "$dir" dotnet test
  else
    skip_step "dotnet test (build failed)"
  fi
  run_step "dotnet list package --vulnerable --include-transitive" "$dir" check_vulnerable_packages
}

# --- Targets ---------------------------------------------------------------------------------------

SNAPSHOT_DIR=""
HIVE_DIR=""
TEMPLATE_SHORT_NAME=""
SOURCE_NAME=""
HIVE_READY=0

# Copies the repository's tracked and untracked-but-not-ignored files, so local build output,
# node_modules and editor state never reach the template or the raw-repo build.
snapshot_repo() {
  local list="$WORK_DIR/logs/snapshot-files.txt"
  mkdir -p "$SNAPSHOT_DIR"
  git -C "$REPO_ROOT" ls-files --cached --others --exclude-standard | while IFS= read -r file; do
    [ -f "$REPO_ROOT/$file" ] && printf '%s\n' "$file"
  done >"$list" || return 1
  [ -s "$list" ] || { echo "No files to snapshot in $REPO_ROOT" >&2; return 1; }
  (cd "$REPO_ROOT" && tar -cf - -T "$list") | (cd "$SNAPSHOT_DIR" && tar -xf -)
}

install_template() {
  [ "$HIVE_READY" -eq 1 ] && return 0
  CURRENT_TARGET="setup"
  if run_step "dotnet new install (custom hive)" "$WORK_DIR" dotnet new install "$SNAPSHOT_DIR" --debug:custom-hive "$HIVE_DIR"; then
    HIVE_READY=1
    return 0
  fi
  return 1
}

verify_raw() {
  local dir
  CURRENT_TARGET="raw"
  local raw_dir="$WORK_DIR/raw"
  rm -rf "$raw_dir"
  cp -R "$SNAPSHOT_DIR" "$raw_dir"
  verify_dotnet "$raw_dir"
  # Raw web sources still hold template conditionals (both branches at once), so only their dependency
  # checks are meaningful here; lint, build and E2E run on the generated combinations.
  npm_projects "$raw_dir" >"$WORK_DIR/logs/raw-npm-projects.txt"
  while IFS= read -r dir <&3; do
    verify_npm_project "$raw_dir" "$dir" "dependencies"
  done 3<"$WORK_DIR/logs/raw-npm-projects.txt"
}

verify_combination() {
  local name="$1" args out dir db agent_docs
  CURRENT_TARGET="$name"
  args="$(combination_args "$name")"
  out="$WORK_DIR/out/$name"
  rm -rf "$out"
  mkdir -p "$WORK_DIR/out"

  if ! install_template; then
    CURRENT_TARGET="$name"
    record FAIL "not verified (template install failed)"
    return
  fi
  CURRENT_TARGET="$name"

  if ! run_step "dotnet new ddd-sln -n $PROJECT_NAME $args" "$WORK_DIR" generate "$out" "$args"; then
    skip_step "everything else (generation failed)"
    return
  fi

  # Before anything builds, so only template output is inspected.
  run_step "no template machinery in the output" "$out" check_no_template_machinery "$out" "$SOURCE_NAME"
  agent_docs="$(arg_value --includeAgentDocs "$args")"
  run_step "agent docs match includeAgentDocs=${agent_docs:-true}" "$out" check_agent_docs "${agent_docs:-true}"

  verify_dotnet "$out"

  db="$(arg_value --db "$args")"
  E2E_CONNECTION_STRING=""
  npm_projects "$out" >"$WORK_DIR/logs/$name-npm-projects.txt"
  while IFS= read -r dir <&3; do
    if [ "$db" = "postgres" ] && [ -z "$E2E_CONNECTION_STRING" ] && has_playwright_config "$dir"; then
      # Not through run_step: its subshell would lose the container name and connection string.
      group_start "$name: start a throwaway PostgreSQL for E2E"
      if start_postgres; then
        record PASS "start a throwaway PostgreSQL for E2E"
      else
        E2E_CONNECTION_STRING=""
        record FAIL "start a throwaway PostgreSQL for E2E"
      fi
      group_end
    fi
    verify_npm_project "$out" "$dir" "full"
  done 3<"$WORK_DIR/logs/$name-npm-projects.txt"
  cleanup
  E2E_CONNECTION_STRING=""
}

print_summary() {
  local target status label failed=0 targets
  echo
  echo "================================ Summary ================================"
  targets="$(cut -f1 "$RESULTS_FILE" | awk '!seen[$0]++')"
  for target in $targets; do
    if grep -q "^$target${TAB}FAIL${TAB}" "$RESULTS_FILE"; then
      printf 'FAIL  %s\n' "$target"
      failed=1
    else
      printf 'PASS  %s\n' "$target"
    fi
    while IFS="$TAB" read -r _ status label; do
      printf '        %-4s  %s\n' "$status" "$label"
    done <<EOF
$(grep "^$target$TAB" "$RESULTS_FILE")
EOF
  done
  echo "========================================================================="
  if [ "$failed" -eq 0 ]; then
    echo "All targets passed."
  else
    echo "Some targets failed."
  fi
  return "$failed"
}

require_tool() {
  command -v "$1" >/dev/null 2>&1 || { echo "Required tool not found: $1" >&2; exit 2; }
}

# --- Main ------------------------------------------------------------------------------------------

main() {
  local targets="" target name valid

  while [ $# -gt 0 ]; do
    case "$1" in
      --list)
        combinations
        exit 0
        ;;
      --list-json)
        { echo raw; combination_names; } | awk 'BEGIN { printf "[" } { printf "%s\"%s\"", (NR > 1 ? "," : ""), $0 } END { print "]" }'
        exit 0
        ;;
      --work-dir)
        [ $# -ge 2 ] || { echo "--work-dir needs a directory" >&2; exit 2; }
        WORK_DIR="$2"
        shift
        ;;
      --keep)
        KEEP=1
        ;;
      --isolate-nuget)
        ISOLATE_NUGET=1
        ;;
      -h | --help)
        usage
        exit 0
        ;;
      -*)
        echo "Unknown option: $1" >&2
        exit 2
        ;;
      all)
        targets="$targets raw $(combination_names | tr '\n' ' ')"
        ;;
      combinations)
        targets="$targets $(combination_names | tr '\n' ' ')"
        ;;
      *)
        valid=0
        [ "$1" = "raw" ] && valid=1
        for name in $(combination_names); do
          [ "$1" = "$name" ] && valid=1
        done
        if [ "$valid" -eq 0 ]; then
          echo "Unknown target: $1 (see --list)" >&2
          exit 2
        fi
        targets="$targets $1"
        ;;
    esac
    shift
  done

  if [ -z "$targets" ]; then
    usage
    exit 2
  fi

  for tool in dotnet node npm git tar; do
    require_tool "$tool"
  done
  for target in $targets; do
    case "$target" in
      *postgres*)
        require_tool docker
        docker info >/dev/null 2>&1 || { echo "Docker is required for $target but is not running." >&2; exit 2; }
        break
        ;;
    esac
  done

  TEMPLATE_SHORT_NAME="$(json_string_field shortName)"
  SOURCE_NAME="$(json_string_field sourceName)"
  if [ -z "$TEMPLATE_SHORT_NAME" ] || [ -z "$SOURCE_NAME" ]; then
    echo "Could not read shortName and sourceName from $TEMPLATE_JSON" >&2
    exit 2
  fi

  if [ -z "$WORK_DIR" ]; then
    WORK_DIR="$(mktemp -d "${TMPDIR:-/tmp}/template-verify.XXXXXX")" || exit 2
    WORK_DIR_CREATED=1
  else
    mkdir -p "$WORK_DIR" || exit 2
  fi
  # Canonical form: `dotnet new install` fails on a hive path with a doubled slash (macOS TMPDIR ends in /).
  WORK_DIR="$(cd "$WORK_DIR" && pwd -P)" || exit 2
  mkdir -p "$WORK_DIR/logs"
  if [ "$ISOLATE_NUGET" -eq 1 ]; then
    cat >"$WORK_DIR/NuGet.config" <<'EOF'
<?xml version="1.0" encoding="utf-8"?>
<configuration>
  <packageSources>
    <clear />
    <add key="nuget.org" value="https://api.nuget.org/v3/index.json" />
  </packageSources>
  <packageSourceMapping>
    <packageSource key="nuget.org">
      <package pattern="*" />
    </packageSource>
  </packageSourceMapping>
</configuration>
EOF
  fi
  RESULTS_FILE="$WORK_DIR/logs/results.tsv"
  : >"$RESULTS_FILE"

  export DOTNET_NOLOGO=1 DOTNET_CLI_TELEMETRY_OPTOUT=1 DOTNET_SKIP_FIRST_TIME_EXPERIENCE=1
  # MSBuild nodes would otherwise outlive the run and keep the temp outputs open.
  export MSBUILDDISABLENODEREUSE=1

  echo "Repository: $REPO_ROOT"
  echo "Work directory: $WORK_DIR"
  echo "Targets:$targets"

  # Steps run in subshells, so state they need later is set here rather than inside them.
  SNAPSHOT_DIR="$WORK_DIR/snapshot"
  HIVE_DIR="$WORK_DIR/hive"
  CURRENT_TARGET="setup"
  if ! run_step "snapshot the repository" "$REPO_ROOT" snapshot_repo; then
    print_summary
    exit 1
  fi

  for target in $targets; do
    if [ "$target" = "raw" ]; then
      verify_raw
    else
      verify_combination "$target"
    fi
  done

  print_summary
}

# One line, so bash has parsed it before main runs: an edit to this file mid-run cannot derail the exit.
main "$@"; exit $?
