# Imagem de produção: o servidor ASP.NET Core já com o site pronto em wwwroot.
FROM node:22-alpine AS web
WORKDIR /web
COPY xadrez-web/package.json xadrez-web/package-lock.json ./
RUN npm ci
COPY xadrez-web/ ./
RUN npm run build

FROM mcr.microsoft.com/dotnet/sdk:11.0 AS servidor
WORKDIR /fonte
COPY Xadrez.Core/Xadrez.Core.csproj Xadrez.Core/
COPY Xadrez.Servidor/Xadrez.Servidor.csproj Xadrez.Servidor/
RUN dotnet restore Xadrez.Servidor
COPY Xadrez.Core/ Xadrez.Core/
COPY Xadrez.Servidor/ Xadrez.Servidor/
RUN dotnet publish Xadrez.Servidor -c Release --no-restore -o /pronto

FROM mcr.microsoft.com/dotnet/aspnet:11.0
# Stockfish: analisa as partidas ranqueadas. curl: verificação de saúde.
RUN apt-get update \
    && apt-get install -y --no-install-recommends stockfish curl \
    && rm -rf /var/lib/apt/lists/* \
    && mkdir /chaves && chown "$APP_UID" /chaves
WORKDIR /app
COPY --from=servidor /pronto ./
COPY --from=web /web/dist ./wwwroot
ENV Analise__Comando=/usr/games/stockfish Chaves__Pasta=/chaves
USER $APP_UID
EXPOSE 8080
HEALTHCHECK --interval=15s --timeout=5s --start-period=40s CMD curl -fsS http://localhost:8080/saude || exit 1
ENTRYPOINT ["dotnet", "Xadrez.Servidor.dll"]
