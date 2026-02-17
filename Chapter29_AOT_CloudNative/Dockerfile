# Chapter 29 — NativeAOT Dockerfile
# Build: docker build -t order-api-aot .
# Run:   docker run -p 8080:8080 order-api-aot

# Stage 1: Build native executable
FROM mcr.microsoft.com/dotnet/sdk:9.0 AS build
RUN apt-get update && apt-get install -y clang zlib1g-dev
WORKDIR /src
COPY *.csproj .
RUN dotnet restore
COPY . .
RUN dotnet publish -c Release -r linux-x64 \
    --self-contained true \
    -p:PublishAot=true \
    -p:InvariantGlobalization=true \
    -o /app/publish

# Stage 2: Minimal runtime (no .NET runtime needed!)
FROM mcr.microsoft.com/dotnet/runtime-deps:9.0-jammy-chiseled AS final
WORKDIR /app
COPY --from=build /app/publish .
EXPOSE 8080
ENV ASPNETCORE_URLS=http://+:8080
ENTRYPOINT ["./Chapter29"]
# Result: ~50MB image vs ~250MB traditional!
