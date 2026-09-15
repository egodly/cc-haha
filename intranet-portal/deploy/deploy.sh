#!/usr/bin/env bash
# 在服务器上部署「公司内网门户」后端 + 电脑端网页。
# 用法（在服务器上）：
#   git clone <repo> && cd cc-haha/intranet-portal
#   cp deploy/.env.example deploy/.env && vim deploy/.env   # 填好密码/密钥
#   ./deploy/deploy.sh
#
# 之后更新代码重新部署，直接再跑一次本脚本即可（幂等）。
set -euo pipefail

cd "$(dirname "${BASH_SOURCE[0]}")/.."   # 切到 intranet-portal 目录

ENV_FILE="deploy/.env"
if [[ ! -f "$ENV_FILE" ]]; then
    echo "缺少 $ENV_FILE，先执行：cp deploy/.env.example $ENV_FILE 并填好内容" >&2
    exit 1
fi

if ! command -v docker >/dev/null 2>&1; then
    echo "未检测到 docker，请先安装 Docker 和 Docker Compose 插件" >&2
    exit 1
fi

COMPOSE="docker compose -f deploy/docker-compose.prod.yml --env-file $ENV_FILE"

echo "==> 构建镜像并启动服务"
$COMPOSE up -d --build

echo "==> 等待后端健康检查"
for i in $(seq 1 30); do
    if curl -fsS http://localhost/health >/dev/null 2>&1; then
        echo "后端已就绪"
        break
    fi
    sleep 2
    if [[ "$i" -eq 30 ]]; then
        echo "后端在 60 秒内未就绪，请用 '$COMPOSE logs backend' 查看日志" >&2
    fi
done

echo "==> 当前容器状态"
$COMPOSE ps

cat <<'EOF'

部署完成。
- 电脑端网页 / API： http://<服务器IP>/  （/api 已由 Nginx 反代到后端）
- 健康检查：         http://<服务器IP>/health
- 默认登录：租户代码 default，账号 admin，密码见 deploy/.env 的 ADMIN_PASSWORD

首次确认数据已建好后，建议把 deploy/.env 里 SEED_RUN_ON_STARTUP 改成 false，
再跑一次本脚本重启 backend，减少每次启动都检查建表的开销。

如需开放公网域名 + HTTPS，可在 Nginx 前再加一层反代（或换 Caddy）并申请证书，
当前配置只监听 80 端口、面向 IP 直连。
EOF
