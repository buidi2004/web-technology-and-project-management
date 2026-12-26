#!/usr/bin/env bash
#
# Chạy môi trường dev của Hệ thống Quản lý Thực tập:
#   - SQL Server 2022 + Qdrant Vector DB (Docker)
#   - Backend  .NET 10 -> http://localhost:5000
#   - Frontend Vite    -> http://localhost:5173
#
# Cách dùng:
#   ./run.sh              # chạy tất cả (DB + backend + frontend)
#   ./run.sh backend      # chỉ DB + backend
#   ./run.sh frontend     # chỉ frontend
#   ./run.sh stop         # dừng backend/frontend do script này khởi chạy + container DB
#   ./run.sh --help
#
set -euo pipefail

ROOT_DIR="$(cd "$(dirname "${BASH_SOURCE[0]}")" && pwd)"
BACKEND_DIR="$ROOT_DIR/backend"
FRONTEND_DIR="$ROOT_DIR/frontend"
LOG_DIR="$ROOT_DIR/logs"

# Mặc định 5055 trên macOS nếu cổng 5000 bị AirPlay Receiver (ControlCe) chiếm; có thể ghi đè qua env BACKEND_PORT.
if [ -n "${BACKEND_PORT:-}" ]; then
  BACKEND_PORT="$BACKEND_PORT"
elif [ "$(uname -s)" = "Darwin" ] && lsof -nP -iTCP:5000 -sTCP:LISTEN 2>/dev/null | grep -qi 'ControlCe'; then
  BACKEND_PORT=5055
else
  BACKEND_PORT=5000
fi
FRONTEND_PORT="${FRONTEND_PORT:-5174}"
BACKEND_PROJECT="src/Internship.Api"
BACKEND_LOG="$LOG_DIR/backend.log"
FRONTEND_LOG="$LOG_DIR/frontend.log"
BACKEND_PID_FILE="$LOG_DIR/backend.pid"
FRONTEND_PID_FILE="$LOG_DIR/frontend.pid"

STARTED_PIDS=()
STOPPING=0

# ---------- tiện ích ----------
info()  { printf '\033[1;34m[run]\033[0m %s\n' "$*"; }
ok()    { printf '\033[1;32m[ ok]\033[0m %s\n' "$*"; }
warn()  { printf '\033[1;33m[warn]\033[0m %s\n' "$*"; }
fail()  { printf '\033[1;31m[fail]\033[0m %s\n' "$*" >&2; }

require_cmd() {
  command -v "$1" >/dev/null 2>&1 || {
    fail "Không tìm thấy '$1'. Hãy cài đặt trước khi chạy."
    exit 1
  }
}

is_port_listening() {
  if command -v ss >/dev/null 2>&1; then
    ss -tlnH "sport = :$1" 2>/dev/null | grep -q .
  else
    lsof -nP -iTCP:"$1" -sTCP:LISTEN >/dev/null 2>&1
  fi
}

wait_for_port() {
  local port="$1" name="$2" timeout="${3:-180}" pid="${4:-}" i=0
  while ! is_port_listening "$port"; do
    if [ -n "$pid" ] && ! kill -0 "$pid" 2>/dev/null; then
      fail "$name đã thoát sớm trước khi mở cổng $port. Xem log bên dưới:"
      tail -n 40 "$LOG_DIR/${name}.log" 2>/dev/null || true
      return 1
    fi
    i=$((i + 1))
    if [ "$i" -ge "$timeout" ]; then
      fail "$name không mở cổng $port sau ${timeout}s. Xem log bên dưới:"
      tail -n 40 "$LOG_DIR/${name}.log" 2>/dev/null || true
      return 1
    fi
    sleep 1
  done
}

# Dừng cả cây tiến trình (dotnet run sinh tiến trình con).
kill_tree() {
  local pid="$1" child
  for child in $(pgrep -P "$pid" 2>/dev/null || true); do
    kill_tree "$child"
  done
  kill "$pid" 2>/dev/null || true
}

cleanup() {
  trap - INT TERM EXIT
  STOPPING=1
  if [ "${#STARTED_PIDS[@]}" -gt 0 ]; then
    info "Đang dừng các tiến trình do script khởi chạy..."
    for pid in "${STARTED_PIDS[@]}"; do
      kill_tree "$pid"
    done
    wait 2>/dev/null || true
  fi
  rm -f "$BACKEND_PID_FILE" "$FRONTEND_PID_FILE"
}

# ---------- Docker / SQL Server ----------
ensure_docker() {
  require_cmd docker
  if docker info >/dev/null 2>&1; then
    return 0
  fi
  warn "Docker daemon chưa chạy, đang thử mở Docker Desktop..."
  if [ "$(uname -s)" = "Darwin" ] && [ -d "/Applications/Docker.app" ]; then
    open -a Docker
  fi
  local i=0
  until docker info >/dev/null 2>&1; do
    i=$((i + 1))
    if [ "$i" -ge 60 ]; then
      fail "Không khởi động được Docker sau 60s. Hãy mở Docker Desktop rồi chạy lại."
      exit 1
    fi
    sleep 2
  done
  ok "Docker đã sẵn sàng"
}

start_db() {
  if docker inspect internship-sqlserver >/dev/null 2>&1; then
    local running
    running="$(docker inspect --format '{{.State.Running}}' internship-sqlserver 2>/dev/null || echo false)"
    if [ "$running" = "true" ]; then
      info "Container internship-sqlserver đang chạy sẵn, bỏ qua docker compose up."
    else
      info "Khởi động lại container internship-sqlserver hiện có..."
      docker start internship-sqlserver >/dev/null
    fi
  else
    info "Khởi động SQL Server (docker compose)..."
    (cd "$ROOT_DIR" && docker compose up -d sqlserver)
  fi

  local i=0 status=""
  while :; do
    status="$(docker inspect --format '{{.State.Health.Status}}' internship-sqlserver 2>/dev/null || echo missing)"
    case "$status" in
      healthy) ok "SQL Server sẵn sàng tại localhost:1433"; break ;;
      missing|unhealthy)
        fail "Container internship-sqlserver ở trạng thái: $status"
        docker logs --tail 30 internship-sqlserver 2>/dev/null || true
        exit 1
        ;;
    esac
    i=$((i + 1))
    if [ "$i" -ge 60 ]; then
      fail "SQL Server chưa healthy sau 120s (trạng thái: $status)."
      exit 1
    fi
    sleep 2
  done
}

start_qdrant() {
  if docker inspect internship-qdrant >/dev/null 2>&1; then
    local running
    running="$(docker inspect --format '{{.State.Running}}' internship-qdrant 2>/dev/null || echo false)"
    if [ "$running" = "true" ]; then
      info "Container internship-qdrant đang chạy sẵn."
    else
      info "Khởi động lại container internship-qdrant..."
      docker start internship-qdrant >/dev/null
    fi
  else
    info "Khởi động Qdrant Vector DB (docker compose)..."
    (cd "$ROOT_DIR" && docker compose up -d qdrant) || {
      warn "Không khởi động được Qdrant — Chatbot RAG sẽ tự fallback sang SQL Server."
      return 0
    }
  fi

  local i=0
  while [ "$i" -lt 20 ]; do
    if curl -sf http://127.0.0.1:6333/readyz >/dev/null 2>&1; then
      ok "Qdrant HNSW Vector DB sẵn sàng tại localhost:6333"
      return 0
    fi
    i=$((i + 1))
    sleep 1
  done
  warn "Qdrant chưa phản hồi /readyz — Chatbot RAG sẽ tự fallback sang SQL Server."
}

# ---------- Backend ----------
is_backend_healthy() {
  curl -sf "http://127.0.0.1:${BACKEND_PORT}/health" >/dev/null 2>&1
}

wait_for_backend() {
  local timeout="${1:-180}" pid="${2:-}" i=0
  while ! is_backend_healthy; do
    if [ -n "$pid" ] && ! kill -0 "$pid" 2>/dev/null; then
      fail "backend đã thoát sớm trước khi phản hồi /health trên cổng $BACKEND_PORT. Xem log bên dưới:"
      tail -n 40 "$BACKEND_LOG" 2>/dev/null || true
      return 1
    fi
    i=$((i + 1))
    if [ "$i" -ge "$timeout" ]; then
      fail "backend không phản hồi /health trên cổng $BACKEND_PORT sau ${timeout}s. Xem log bên dưới:"
      tail -n 40 "$BACKEND_LOG" 2>/dev/null || true
      return 1
    fi
    sleep 1
  done
}

start_backend() {
  if is_backend_healthy; then
    ok "Backend đang chạy khỏe sẵn tại http://localhost:$BACKEND_PORT"
    return 0
  fi
  if is_port_listening "$BACKEND_PORT"; then
    warn "Cổng $BACKEND_PORT đang bị tiến trình khác chiếm (không phản hồi /health) — tự chuyển sang cổng trống."
    while is_port_listening "$BACKEND_PORT"; do
      BACKEND_PORT=$((BACKEND_PORT + 1))
    done
  fi

  local dotnet_bin=""
  if command -v dotnet >/dev/null 2>&1 && dotnet --list-sdks 2>/dev/null | grep -q '^10\.'; then
    dotnet_bin="$(command -v dotnet)"
  else
    local candidate
    for candidate in /usr/lib/dotnet/dotnet /usr/share/dotnet/dotnet "$HOME/.dotnet/dotnet"; do
      if [ -x "$candidate" ] && "$candidate" --list-sdks 2>/dev/null | grep -q '^10\.'; then
        dotnet_bin="$candidate"
        export DOTNET_ROOT="$(dirname "$candidate")"
        export PATH="$DOTNET_ROOT:$PATH"
        break
      fi
    done
  fi
  if [ -z "$dotnet_bin" ]; then
    fail "Backend cần .NET 10 SDK (backend/global.json ghim 10.0). Tải tại https://dotnet.microsoft.com/download"
    exit 1
  fi
  mkdir -p "$LOG_DIR"
  local sim_flag="${Blockchain__UseSimulation:-true}"
  if [ -n "${Blockchain__PrivateKey:-}" ]; then
    sim_flag="${Blockchain__UseSimulation:-false}"
  fi
  local restore_flag=""
  if [ -f "$BACKEND_DIR/$BACKEND_PROJECT/obj/project.assets.json" ]; then
    restore_flag="--no-restore"
  fi
  info "Chạy backend (.NET 10, cổng $BACKEND_PORT, BlockchainSim=$sim_flag) — log: $BACKEND_LOG"
  (
    cd "$BACKEND_DIR"
    unset CustomBeforeMicrosoftCommonTargets CustomAfterMicrosoftCommonTargets \
      CustomBeforeMicrosoftCSharpTargets CustomAfterMicrosoftCSharpTargets \
      MSBuildUserExtensionsPath
    ASPNETCORE_ENVIRONMENT="Development" \
    Urls="http://0.0.0.0:${BACKEND_PORT}" \
    Blockchain__UseSimulation="$sim_flag" \
    exec "$dotnet_bin" run --project "$BACKEND_PROJECT" --no-launch-profile $restore_flag
  ) >"$BACKEND_LOG" 2>&1 &
  local pid=$!
  STARTED_PIDS+=("$pid")
  echo "$pid" >"$BACKEND_PID_FILE"

  if ! wait_for_backend 240 "$pid"; then
    exit 1
  fi
  ok "Backend: http://localhost:$BACKEND_PORT (Scalar API docs: /scalar/v1)"
}

# ---------- Frontend ----------
start_frontend() {
  local port="$FRONTEND_PORT"
  while is_port_listening "$port"; do
    port=$((port + 1))
  done
  if [ "$port" -ne "$FRONTEND_PORT" ]; then
    warn "Cổng $FRONTEND_PORT đang bị tiến trình khác sử dụng — chuyển frontend sang cổng $port."
  fi

  require_cmd npm
  if [ ! -d "$FRONTEND_DIR/node_modules" ]; then
    info "Chưa có node_modules, đang chạy npm install..."
    (cd "$FRONTEND_DIR" && npm install)
  fi

  FRONTEND_PORT="$port"
  mkdir -p "$LOG_DIR"
  info "Chạy frontend (Vite, API=http://localhost:$BACKEND_PORT/api) — log: $FRONTEND_LOG"
  (
    cd "$FRONTEND_DIR"
    VITE_API_URL="http://localhost:${BACKEND_PORT}/api" \
    exec npm run dev -- --host --port "$port" --strictPort
  ) >"$FRONTEND_LOG" 2>&1 &
  local pid=$!
  STARTED_PIDS+=("$pid")
  echo "$pid" >"$FRONTEND_PID_FILE"

  if ! wait_for_port "$port" frontend 120 "$pid"; then
    exit 1
  fi
  ok "Frontend: http://localhost:$port"
}

# ---------- stop ----------
stop_all() {
  info "Dừng backend/frontend..."
  for file in "$BACKEND_PID_FILE" "$FRONTEND_PID_FILE"; do
    if [ -f "$file" ]; then
      kill_tree "$(cat "$file")"
      rm -f "$file"
    fi
  done
  # Dọn tiến trình còn sót lại trên cổng dev (tránh kill nhầm ControlCe của macOS).
  for port in "$BACKEND_PORT" "$FRONTEND_PORT"; do
    local pids
    pids="$(lsof -nP -iTCP:"$port" -sTCP:LISTEN 2>/dev/null | awk 'NR>1 && $1 !~ /ControlCe/ {print $2}' | sort -u || true)"
    [ -n "$pids" ] && kill $pids 2>/dev/null || true
  done
  if command -v docker >/dev/null 2>&1 && docker info >/dev/null 2>&1; then
    (cd "$ROOT_DIR" && docker compose stop sqlserver qdrant) >/dev/null 2>&1 || true
    ok "Đã dừng SQL Server & Qdrant"
  fi
  ok "Đã dọn xong"
}

usage() {
  awk 'NR > 1 && /^#/ { sub(/^# ?/, ""); print; next } NR > 1 { exit }' "${BASH_SOURCE[0]}"
}

# ---------- main ----------
main() {
  local target="${1:-all}"
  case "$target" in
    -h|--help|help) usage; exit 0 ;;
    stop) stop_all; exit 0 ;;
    all|backend|frontend) ;;
    *) fail "Tham số không hợp lệ: $target"; usage; exit 1 ;;
  esac

  mkdir -p "$LOG_DIR"
  trap cleanup INT TERM EXIT

  if [ "$target" = "all" ] || [ "$target" = "backend" ]; then
    ensure_docker
    start_db
    start_qdrant
    start_backend
  fi
  if [ "$target" = "all" ] || [ "$target" = "frontend" ]; then
    start_frontend
  fi

  if [ "${#STARTED_PIDS[@]}" -eq 0 ]; then
    warn "Không có tiến trình nào được khởi chạy (cổng đã bận)."
    trap - INT TERM EXIT
    exit 0
  fi

  echo
  ok "Môi trường dev đang chạy. Ctrl+C để dừng."
  echo "     Backend  : http://localhost:$BACKEND_PORT  (log: logs/backend.log)"
  echo "     Frontend : http://localhost:$FRONTEND_PORT  (log: logs/frontend.log)"
  echo

  # Giữ script sống và thoát nếu một tiến trình chết.
  while :; do
    if [ "$STOPPING" -eq 1 ]; then
      exit 0
    fi
    for pid in "${STARTED_PIDS[@]}"; do
      if ! kill -0 "$pid" 2>/dev/null; then
        if [ "$STOPPING" -eq 1 ]; then
          exit 0
        fi
        fail "Một tiến trình đã dừng (pid $pid). Xem log trong $LOG_DIR/"
        exit 1
      fi
    done
    sleep 2
  done
}

main "$@"
