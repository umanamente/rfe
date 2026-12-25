#!/bin/sh
# Merges the branch "next" into the present one. It holds what the site needs for the next version of the mod: articles about new functions
# and stand-ins for the classes of the game that the new code uses. Without such a branch nothing happens.
set -e
code=0
git ls-remote --exit-code origin refs/heads/next > /dev/null || code=$?
[ "$code" != 2 ] || { echo 'There is no branch "next".'; exit 0; }
[ "$code" = 0 ] || exit "$code"
git fetch -q origin refs/heads/next
git -c user.name='github-actions[bot]' -c user.email='41898282+github-actions[bot]@users.noreply.github.com' merge --no-edit -m 'Merge the changes for the next version of the mod' FETCH_HEAD
