# Running the API

Secrets are **not** in `appsettings.json`, the Docker image or git. They live in
`RealEstate.API/.env` (copy `RealEstate.API/.env.example`). The API refuses to start and
lists the missing keys if something is not set.

## Visual Studio — "Container (Dockerfile)" profile
Nothing extra to do: the `.csproj` passes `.env` to the container
(`DockerfileRunEnvironmentFiles`) and mounts `certs/` for HTTPS (`DockerfileRunArguments`).
The API is on http://localhost:5000 and https://localhost:5001.

## dotnet run / "http" or "https" profile
`Program.cs` reads `RealEstate.API/.env` at startup.

## Plain docker
```
docker build -t realestate-api -f RealEstate.API/Dockerfile .
docker run --env-file RealEstate.API/.env -p 5000:8080 -p 5001:8081 \
  -v "$(pwd)/certs:/root/certs:ro" \
  -e ASPNETCORE_URLS="http://+:8080;https://+:8081" \
  -e ASPNETCORE_Kestrel__Certificates__Default__Path=/root/certs/aspnetapp.pfx \
  realestate-api
```
Without the `-v`/`-e` HTTPS lines the container serves HTTP on 8080 only.

## HTTPS certificate
Not committed. Create one (and put its password in `.env`):
```
dotnet dev-certs https -ep certs/aspnetapp.pfx -p <new-password>
dotnet dev-certs https --trust
```
