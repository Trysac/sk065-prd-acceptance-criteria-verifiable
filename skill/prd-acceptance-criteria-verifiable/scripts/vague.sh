#!/bin/sh
# SK065-R01 (lite): vague terms without a figure within four words.
# usage: vague.sh <file.md>   exit 0 none, 1 findings, 2 usage error
if [ "$#" -ne 1 ]; then
  echo "usage: vague.sh <file.md>" >&2
  exit 2
fi
file=$1
if [ ! -f "$file" ] || [ ! -s "$file" ] || ! grep -q '[^[:space:]]' "$file"; then
  echo "vague.sh: cannot read or empty file" >&2
  exit 2
fi
# data only, never executed: the vague term list (mirrors data/vague.txt)
terms="fast faster quick quickly easy easily intuitive user-friendly simple seamless robust scalable efficient flexible modern rápido rápida rápidamente fácil fácilmente intuitivo intuitiva sencillo sencilla eficiente escalable robusto robusta"
awk -v file="$file" -v terms="$terms" '
BEGIN {
  count = split(terms, list, " ")
  for (i = 1; i <= count; i++) vague[list[i]] = 1
}
/^[ \t]*```/ { fence = !fence; next }
fence { next }
/^[ \t]*[#>|]/ { next }
{
  text = tolower($0)
  gsub(/\[/, " ", text)
  gsub(/\]/, " ", text)
  gsub(/[ \t.,;:!?()"*_<>{}\/|+=`#]+/, " ", text)
  n = split(text, word, " ")
  m = 0
  for (i = 1; i <= n; i++) {
    t = word[i]
    sub(/^[-\047]+/, "", t)
    sub(/[-\047]+$/, "", t)
    if (t != "") { m++; tok[m] = t }
  }
  reported = 0
  for (i = 1; i <= m && !reported; i++) {
    if (!(tok[i] in vague)) continue
    near = 0
    from = i - 4
    if (from < 1) from = 1
    to = i + 4
    if (to > m) to = m
    for (j = from; j <= to; j++) {
      if (j != i && substr(tok[j], 1, 1) ~ /[0-9]/) near = 1
    }
    if (!near) {
      printf "%s:%d: SK065-R01 vague term %s without a figure\n", file, NR, tok[i]
      found = 1
      reported = 1
    }
  }
}
END { exit found ? 1 : 0 }
' "$file"
