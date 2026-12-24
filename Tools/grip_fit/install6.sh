# install6.sh names..: the hold now in out6 goes to keep_r6 (once), the relaxed one takes its place
cd _work/grip; for n in "$@"; do case $n in Remy_sar21_L|Remy_sar21_R) echo "$n is set by the user: skipped"; continue;; esac; [ -e keep_r6/$n.pkl ] || cp -p out6/$n.pkl keep_r6/; [ -e keep_r6/$n.png ] || cp -p out6/$n.png keep_r6/; cp out6_new/$n.pkl out6/$n.pkl; done; ls keep_r6 | grep -c pkl
