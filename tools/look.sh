#!/bin/bash
# look.sh [seconds]  < commands     sends a request to the photo session and waits for its report
D=/c/Users/brink/Documents/Games/omnivex/Logs/look; T=${1:-110}
rm -f $D/done.txt; cat > $D/request.tmp; mv $D/request.tmp $D/request.txt
for i in $(seq 1 $T); do [ -f $D/done.txt ] && break; sleep 1; done
[ -f $D/done.txt ] && cat $D/done.txt || echo "(not done after $T s)"
