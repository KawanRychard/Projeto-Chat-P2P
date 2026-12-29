@echo off
echo ===================================
echo Chat P2P - Compilação e Execução
echo ===================================
echo.

echo [1/3] Verificando .NET...
dotnet --version
if errorlevel 1 (
    echo ERRO: .NET não está instalado!
    pause
    exit /b 1
)
echo.

echo [2/3] Restaurando dependências...
dotnet restore
if errorlevel 1 (
    echo ERRO: Falha ao restaurar dependências!
    pause
    exit /b 1
)
echo.

echo [3/3] Compilando projeto...
dotnet build
if errorlevel 1 (
    echo ERRO: Falha ao compilar!
    pause
    exit /b 1
)
echo.

echo ===================================
echo Compilação concluída com sucesso!
echo ===================================
echo.
echo Deseja executar a aplicação agora? (S/N)
set /p run=
if /i "%run%"=="S" (
    echo Iniciando aplicação...
    dotnet run
) else (
    echo Para executar depois, use: dotnet run
)
pause
