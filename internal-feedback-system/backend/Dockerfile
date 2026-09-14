# 多阶段构建：.NET 10（最新 LTS）
FROM mcr.microsoft.com/dotnet/sdk:10.0 AS build
WORKDIR /src

# 先还原（利用层缓存）
COPY src/IntranetFeedback.Api/IntranetFeedback.Api.csproj src/IntranetFeedback.Api/
RUN dotnet restore src/IntranetFeedback.Api/IntranetFeedback.Api.csproj

# 再编译发布
COPY . .
RUN dotnet publish src/IntranetFeedback.Api/IntranetFeedback.Api.csproj -c Release -o /app /p:UseAppHost=false

FROM mcr.microsoft.com/dotnet/aspnet:10.0 AS runtime
WORKDIR /app
COPY --from=build /app .
# 附件私有存储目录（可挂载卷持久化）
RUN mkdir -p /app/storage
EXPOSE 8080
ENV ASPNETCORE_URLS=http://+:8080
ENTRYPOINT ["dotnet", "IntranetFeedback.Api.dll"]
