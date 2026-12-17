#!/usr/bin/env bash
set -euo pipefail

SKILLS=(
  ask-matt
  code-review
  domain-modeling
  grill-me
  grill-with-docs
  grilling
  implement
  implement-spec
  improve-codebase-architecture
  pr
  prototype
  research
  retro
  setup-matt-pocock-skills
  tdd
  to-questionnaire
  to-spec
  to-tickets
  triage
  wait-what
  wayfinder
  writing-for-agents
)

SKILL_ARGS=()
for skill in "${SKILLS[@]}"; do
  SKILL_ARGS+=(--skill "$skill")
done

npx -y skills add mattpocock/skills "${SKILL_ARGS[@]}" -y
