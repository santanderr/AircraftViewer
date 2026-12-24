#!/usr/bin/env bash
# Prints the next version tag for HEAD, or nothing if HEAD is already tagged.
# The bump comes from the commit messages since the last tag; see README.md.
set -euo pipefail

tag_pattern='^v[0-9]+\.[0-9]+\.[0-9]+$'

if git tag --points-at HEAD | grep -qE "$tag_pattern"; then
    exit 0
fi

last=$(git tag --merged HEAD --sort=-v:refname | grep -m1 -E "$tag_pattern" || true)
if [[ -z $last || $last == v0.* ]]; then
    # The app showed a hand-written 1.0.1 before tags existed; carry on from it.
    # v0.1.0 was tagged before that was noticed.
    echo "v1.0.2"
    exit 0
fi

IFS=. read -r major minor patch <<< "${last#v}"
subjects=$(git log --format=%s "$last..HEAD")
bodies=$(git log --format=%b "$last..HEAD")

if grep -qE '^[a-zA-Z]+(\([^)]*\))?!:' <<< "$subjects" ||
   grep -qE '^BREAKING[ -]CHANGE:' <<< "$bodies"; then
    bump=major
elif grep -qiE '^feat(\([^)]*\))?:' <<< "$subjects"; then
    bump=minor
else
    bump=patch
fi

case $bump in
    major) echo "v$((major + 1)).0.0" ;;
    minor) echo "v$major.$((minor + 1)).0" ;;
    patch) echo "v$major.$minor.$((patch + 1))" ;;
esac
