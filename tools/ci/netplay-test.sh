#!/usr/bin/env bash
# Two-peer LAN netplay test: discovery by code, synced match, joiner-first
# rematch, and lobby rejoin with the joiner entering the match 20s before
# the host (its dial must outlive the old fixed attempt budget).
#
# Runs two instances of the exported game pack. When possible each peer gets
# its own network namespace joined by a veth pair (10.99.0.1 <-> 10.99.0.2),
# so discovery broadcast crosses a link exactly like two devices on one LAN
# and the two peers never fight over the same UDP ports on one stack.
# Without sudo/iproute2 it falls back to one namespace (broadcast loopback),
# which is weaker evidence and is reported as such in the log.
#
# Env: GODOT=/path/to/godot (required), NIZAL_ROOM=4242, KEEP_SCRATCH=1
# Exit 0 only if BOTH peers log DISCOVERY_OK, MATCH_SYNCED, REMATCH_SYNCED
# and REJOIN_SYNCED.
set -uo pipefail

ROOT="$(cd "$(dirname "${BASH_SOURCE[0]}")/../.." && pwd)"
ROOM="${NIZAL_ROOM:-4242}"
OUT="${NETPLAY_OUT:-$ROOT/netplay-results}"
SCRATCH="${NETPLAY_SCRATCH:-$(mktemp -d /tmp/nizal-netplay.XXXXXX)}"
mkdir -p "$OUT"
: "${GODOT:?set GODOT to the Godot 4.7.2 mono binary}"
export TMPDIR="${TMPDIR:-/tmp}"

echo "== netplay test: root=$ROOT scratch=$SCRATCH room=$ROOM"
"$GODOT" --version || exit 1

# --- scratch copy: harness autoload + tools included + x86_64 pack --------
mkdir -p "$SCRATCH/project"
rsync -a --exclude .git --exclude netplay-results --exclude build \
  "$ROOT/" "$SCRATCH/project/"
cd "$SCRATCH/project"
sed -i 's|exclude_filter="tools/\*,RepoAssets/\*"|exclude_filter="RepoAssets/*"|' export_presets.cfg
sed -i 's|architectures/arm64-v8a=true|architectures/arm64-v8a=false|' export_presets.cfg
sed -i 's|architectures/x86_64=false|architectures/x86_64=true|' export_presets.cfg
# Register the harness as an autoload in the scratch copy only.
if ! grep -q NetplayHarness project.godot; then
  sed -i 's|^LoadingScreenManager=.*|&\nNetplayHarness="*res://tools/ci/netplay_harness.gd"|' project.godot
fi
grep -A4 '^\[autoload\]' project.godot

"$GODOT" --headless --path . --import >"$OUT/import.log" 2>&1 || true
# The exported Android pack alone does NOT load the C# assembly when run by
# the desktop editor binary: every C# script fails to instantiate. The
# proven local recipe launches the pack with cwd inside a scratch copy that
# has a Debug build, whose .godot/mono/temp/bin/Debug assembly the loader
# finds. Fresh CI checkouts have no build output, so build it here.
echo "== dotnet build (C# assembly for pack launch)"
dotnet build -v q --nologo >"$OUT/dotnet-build.log" 2>&1 || {
  echo "FAIL_CSHARP_ASSEMBLY: dotnet build failed"; tail -30 "$OUT/dotnet-build.log"; exit 1; }
if [ ! -f ".godot/mono/temp/bin/Debug/Sakuga Engine.dll" ]; then
  echo "FAIL_CSHARP_ASSEMBLY: Debug assembly missing after build"; exit 1
fi
"$GODOT" --headless --path . --export-pack Android "$SCRATCH/nizal.pck" \
  >"$OUT/export-pack.log" 2>&1
if [ ! -s "$SCRATCH/nizal.pck" ]; then
  echo "FAIL: pack export produced nothing"; tail -30 "$OUT/export-pack.log"; exit 1
fi
ls -lh "$SCRATCH/nizal.pck"

# --- network namespaces (preferred) ---------------------------------------
USE_NETNS=0
cleanup_netns() {
  if [ "$USE_NETNS" = 1 ]; then
    sudo ip netns del nizal0 2>/dev/null || true
    sudo ip netns del nizal1 2>/dev/null || true
  fi
}
trap cleanup_netns EXIT
if command -v ip >/dev/null && sudo -n true 2>/dev/null; then
  cleanup_netns
  if sudo ip netns add nizal0 && sudo ip netns add nizal1 \
     && sudo ip link add veth-nizal0 type veth peer name veth-nizal1 \
     && sudo ip link set veth-nizal0 netns nizal0 \
     && sudo ip link set veth-nizal1 netns nizal1 \
     && sudo ip netns exec nizal0 ip addr add 10.99.0.1/24 dev veth-nizal0 \
     && sudo ip netns exec nizal1 ip addr add 10.99.0.2/24 dev veth-nizal1 \
     && sudo ip netns exec nizal0 ip link set veth-nizal0 up \
     && sudo ip netns exec nizal0 ip link set lo up \
     && sudo ip netns exec nizal1 ip link set veth-nizal1 up \
     && sudo ip netns exec nizal1 ip link set lo up; then
    USE_NETNS=1
    echo "== network: two namespaces, host 10.99.0.1 joiner 10.99.0.2"
    sudo ip netns exec nizal0 ping -c1 -W2 10.99.0.2 || echo "WARN: veth ping failed"
  else
    echo "WARN: netns setup failed, falling back to one namespace"
    cleanup_netns
  fi
else
  echo "WARN: no sudo/iproute2, falling back to one namespace (weaker evidence)"
fi
echo "USE_NETNS=$USE_NETNS" > "$OUT/topology.txt"

# --- launch both peers ------------------------------------------------------
run_peer() {
  local role="$1"
  local home="$SCRATCH/home$role"
  mkdir -p "$home"
  local cmd=(env "HOME=$home" "NIZAL_ROLE=$role" "NIZAL_ROOM=$ROOM"
    LIBGL_ALWAYS_SOFTWARE=1
    xvfb-run -a --server-args="-screen 0 1280x720x24"
    "$GODOT" --main-pack "$SCRATCH/nizal.pck" --resolution 1280x720)
  if [ "$USE_NETNS" = 1 ]; then
    sudo ip netns exec "nizal$role" runuser -u "$(id -un)" -- "${cmd[@]}"
  else
    "${cmd[@]}"
  fi
}

cd "$SCRATCH/project"
timeout --signal=TERM 900 bash -c "$(declare -f run_peer); USE_NETNS=$USE_NETNS SCRATCH=$SCRATCH GODOT=$GODOT ROOM=$ROOM run_peer 0" \
  >"$OUT/host.log" 2>&1 &
HOST_PID=$!
sleep 3
timeout --signal=TERM 900 bash -c "$(declare -f run_peer); USE_NETNS=$USE_NETNS SCRATCH=$SCRATCH GODOT=$GODOT ROOM=$ROOM run_peer 1" \
  >"$OUT/joiner.log" 2>&1 &
JOIN_PID=$!

# Fail fast if the C# assembly did not load: that error floods the log and
# the harness can never drive the menus, so do not burn the full timeout.
while kill -0 $HOST_PID 2>/dev/null || kill -0 $JOIN_PID 2>/dev/null; do
  if grep -q "Cannot instantiate C# script" "$OUT/host.log" "$OUT/joiner.log" 2>/dev/null; then
    echo "FAIL_CSHARP_ASSEMBLY: C# scripts cannot instantiate, killing peers"
    kill $HOST_PID $JOIN_PID 2>/dev/null || true
    break
  fi
  sleep 2
done
wait $HOST_PID; HOST_RC=$?
wait $JOIN_PID; JOIN_RC=$?
echo "== host exit=$HOST_RC joiner exit=$JOIN_RC"

fail=0
for peer in host joiner; do
  for marker in DISCOVERY_OK MATCH_SYNCED REMATCH_SYNCED REJOIN_SYNCED; do
    if grep -q "$marker" "$OUT/$peer.log"; then
      grep "$marker" "$OUT/$peer.log" | head -1
    else
      echo "FAIL: $peer missing $marker"
      fail=1
    fi
  done
  if grep -q "NETPLAY_FAIL" "$OUT/$peer.log"; then
    grep "NETPLAY_FAIL" "$OUT/$peer.log" | head -1
    fail=1
  fi
done

if [ "$fail" != 0 ]; then
  for peer in host joiner; do
    echo "----- $peer.log (tail) -----"
    tail -40 "$OUT/$peer.log"
  done
  echo "NETPLAY TEST FAILED (logs in $OUT)"
  exit 1
fi
echo "NETPLAY TEST PASSED: discovery + match + joiner-first rematch + delayed-host rejoin on both peers"
[ "${KEEP_SCRATCH:-0}" = 1 ] || rm -rf "$SCRATCH"
