# 部署到服务器（如 47.115.173.44）

面向裸机/云主机的生产部署：Docker Compose 起 MySQL + Redis + 后端(.NET) + 前端(Nginx 静态站点 + `/api` 反代)，只暴露一个 80 端口。

> 这份说明假设你在**服务器上**（能真正 SSH 上去的环境）执行，而不是在当前这个无法访问公网 IP 的沙箱里。

## 前置条件

- 服务器已安装 Docker + Docker Compose 插件（`docker compose version` 能正常输出）
- 安全组/防火墙放行 80 端口（以及你用来 SSH 的 22 端口）
- 能拉取本仓库代码（`git clone` 或已同步好文件）

没有 Docker 的话（以 Ubuntu/Debian 为例）：

```bash
curl -fsSL https://get.docker.com | sh
systemctl enable --now docker
```

## 部署步骤

```bash
# 1. 拉代码
git clone <本仓库地址> cc-haha
cd cc-haha/intranet-portal

# 2. 配置密钥（务必修改默认值，尤其是 MYSQL_ROOT_PASSWORD / JWT_SIGNING_KEY / ADMIN_PASSWORD）
cp deploy/.env.example deploy/.env
vim deploy/.env
#   PUBLIC_ORIGIN 按实际服务器地址填，比如 http://47.115.173.44

# 3. 一键构建启动
./deploy/deploy.sh
```

脚本会构建镜像、启动全部服务、等待后端健康检查通过，并打印访问方式。

## 更新部署

代码有更新后，服务器上拉新代码再跑一次脚本即可（幂等，不会重复建管理员；有新迁移会自动建/改表）：

```bash
cd cc-haha/intranet-portal
git pull
./deploy/deploy.sh
```

## 验证

```bash
curl http://47.115.173.44/health          # 后端健康检查，经 Nginx 转发
```

浏览器打开 `http://47.115.173.44/`，用租户代码 `default`、账号 `admin`、`deploy/.env` 里配置的 `ADMIN_PASSWORD` 登录电脑端。

## 关于建表/初始数据

建表/改表现在用 EF Core Migrations，容器每次启动都会自动跑（`db.Database.MigrateAsync()`，幂等，已是最新结构时什么都不做），不受下面的开关影响，不用手动操作。

`deploy/.env` 的 `SEED_RUN_ON_STARTUP` 只控制**要不要植入/回填数据**（默认租户、管理员账号、部门，以及 RBAC 的权限目录/各租户系统角色/用户角色回填）——`Program.cs` 里的 `DbInitializer` + `RbacSeeder`。默认 `true` 方便首次部署，逻辑是幂等的（已有数据不会重复创建）。首次确认数据建好后，建议改成 `false` 并 `./deploy/deploy.sh` 重启一次，减少每次启动都跑一遍检查的开销。

## 关于 HTTPS / 域名

当前配置只监听 80 端口，直接用服务器 IP 访问，适合先跑起来验证。后续如果要挂域名 + HTTPS，两种常见做法：

- 在这套 Compose 前面再加一层 Caddy/Nginx + Let's Encrypt 反代到 `web` 服务的 80 端口；
- 或者把 `web` 服务的 Nginx 配置（`clients/web-admin/nginx.conf`）直接改成监听 443 并挂证书。

域名解析、证书申请这些需要你在服务器上（或 DNS 服务商那边）操作，这里没有帮你预配置。

## 常用运维命令

```bash
cd cc-haha/intranet-portal
docker compose -f deploy/docker-compose.prod.yml --env-file deploy/.env ps
docker compose -f deploy/docker-compose.prod.yml --env-file deploy/.env logs -f backend
docker compose -f deploy/docker-compose.prod.yml --env-file deploy/.env restart backend
docker compose -f deploy/docker-compose.prod.yml --env-file deploy/.env down       # 停止（加 -v 会连数据卷一起删）
```

## 数据备份

数据库和附件都在具名卷里（`mysql-data`、`attachments`），不会随容器重建丢失，但服务器本身没有额外备份。上线前建议至少做：

```bash
# 备份 MySQL
docker compose -f deploy/docker-compose.prod.yml --env-file deploy/.env exec mysql \
    sh -c 'mysqldump -uroot -p"$MYSQL_ROOT_PASSWORD" intranet_portal' > backup.sql
```
