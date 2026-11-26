@echo off
setlocal

set "localPath=C:\Users\miyuj\Desktop\localexcel"

rem 引数のファイル名と拡張子を取得
set "fileName=%~nx1"
set "ext=%~x1"

rem 小文字の拡張子を判定
set "valid="
for %%e in (.doc .docx .xls .xlsx .xlsm .xlsb .ppt .pptx .pptm) do (
    if "%ext%"=="%%e" set "valid=1"
)

rem 大文字の拡張子を判定
for %%e in (.DOC .DOCX .XLS .XLSX .XLSM .XLSB .PPT .PPTX .PPTM) do (
    if "%ext%"=="%%e" set "valid=1"
)

rem 注意：cmdのifによる文字列比較は、既定では大文字・小文字を区別しない。
rem そのため、.Docxなどの大文字・小文字が混在した拡張子も対象になる。

if not defined valid (
    echo 対象外の拡張子です。
    pause
    exit /b 1
)

if not exist "%localPath%\" (
    echo ローカルフォルダが存在しません
    pause
    exit /b 1
)

rem コピー先に同名ファイルが存在する場合、更新日時を比較
if exist "%localPath%\%fileName%" (
    for %%f in ("%~1") do set "srcTime=%%~tf"
    for %%f in ("%localPath%\%fileName%") do set "dstTime=%%~tf"

    rem 注意：%%~tで取得する更新日時は、Windowsの日時表示形式に依存する。
    rem 表示形式や精度の影響を受けるため、厳密な日時比較には適さない場合がある。

    if "%srcTime%"=="%dstTime%" goto OpenFile
)

rem コピー元とコピー先の更新日時が異なる場合、またはコピー先が存在しない場合
copy /Y "%~1" "%localPath%\%fileName%" >nul
if errorlevel 1 (
    echo ファイルのコピーに失敗しました。
    pause
    exit /b 1
)

:OpenFile
rem コピー先のファイルを開く
start "" "%localPath%\%fileName%"

exit /b 0
