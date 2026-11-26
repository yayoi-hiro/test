$folder = "C:\Users\miyuj\Desktop\ex"
$outFile = "C:\Users\miyuj\Desktop\ex\Result.xlsx"
$verticalOutput = $true   # $true：縦方向、$false：横方向
$targetColumn = 2         # 対象列（A=1, B=2, C=3...）

# 複数ブック、複数シートの特定列を一つのエクセルファイルに集約
# 出力方法　一列に並べる　または　横に列を並べる
# 空白セルは無視

# 出力先が開かれている場合は中断
if (Test-Path -LiteralPath $outFile) {
    try {
        $stream = [System.IO.File]::Open(
            $outFile,
            [System.IO.FileMode]::Open,
            [System.IO.FileAccess]::ReadWrite,
            [System.IO.FileShare]::None
        )
        $stream.Close()
        $stream.Dispose()
    }
    catch {
        Write-Host "エラー: $outFile は現在開かれています。閉じてから再実行してください。"
        exit 1
    }
}

$excel = $null
$outBook = $null
$outSheet = $null

try {
    $excel = New-Object -ComObject Excel.Application
    $excel.Visible = $false
    $excel.DisplayAlerts = $false

    $outBook  = $excel.Workbooks.Add()
    $outSheet = $outBook.Sheets.Item(1)

    # 出力ファイル自身を除外して対象Excelを取得
    $files = Get-ChildItem -LiteralPath $folder -File |
             Where-Object {
                 ($_.Extension -in ".xlsx", ".xlsm", ".xls") -and
                 ($_.FullName -ne $outFile)
             }

    $colOut = 1
    $rowOut = 1

    foreach ($file in $files) {
        $wb = $null
        try {
            $wb = $excel.Workbooks.Open($file.FullName, $false, $true) # 読み取り専用で開く

            foreach ($sh in $wb.Sheets) {
                try {
                    # ワークシート以外（グラフシート等）はスキップ
                    if ($sh.Type -ne -4167) { continue } # -4167 = xlWorksheet

                    $lastRow = $sh.Cells($sh.Rows.Count, $targetColumn).End(-4162).Row # -4162 = xlUp
                    # 1行目：シート名
                    Write-Host "$($file.BaseName)_$($sh.Name)"

                    $list = New-Object System.Collections.Generic.List[object]
                    $list.Add("$($file.BaseName)_$($sh.Name)")

                    if ($lastRow -ge 1) {
                        $rawVal = $sh.Range($sh.Cells(1, $targetColumn), $sh.Cells($lastRow, $targetColumn)).Value2

                        if ($rawVal -is [System.Array]) {
                            foreach ($v in $rawVal) {
                                if ($null -ne $v -and "$v" -ne "") {
                                    $list.Add($v)
                                }
                            }
                        }
                        elseif ($null -ne $rawVal -and "$rawVal" -ne "") {
                            $list.Add($rawVal)
                        }
                    }

                    $rowCount = $list.Count
                    if ($rowCount -gt 0) {
                        $data = [System.Object[,]]::new($rowCount, 1)
                        for ($i = 0; $i -lt $rowCount; $i++) {
                            $data[$i, 0] = $list[$i]
                        }

                        if ($verticalOutput) {
                            $outSheet.Cells($rowOut, 1).Resize($rowCount, 1).Value2 = $data
                            $rowOut += $rowCount
                        }
                        else {
                            $outSheet.Cells(1, $colOut).Resize($rowCount, 1).Value2 = $data
                            $colOut++
                        }
                    }
                }
                finally {
                    if ($null -ne $sh) {
                        [System.Runtime.InteropServices.Marshal]::ReleaseComObject($sh) | Out-Null
                    }
                }
            }
        }
        finally {
            if ($null -ne $wb) {
                $wb.Close($false)
                [System.Runtime.InteropServices.Marshal]::ReleaseComObject($wb) | Out-Null
            }
        }
    }

    if (Test-Path -LiteralPath $outFile) {
        Remove-Item -LiteralPath $outFile -Force
    }

    # 51 = xlOpenXMLWorkbook (.xlsx)
    $outBook.SaveAs($outFile, 51)
    Write-Host "完了: $outFile"
}
finally {
    if ($null -ne $outSheet) { [System.Runtime.InteropServices.Marshal]::ReleaseComObject($outSheet) | Out-Null }
    if ($null -ne $outBook)  {
        $outBook.Close($false)
        [System.Runtime.InteropServices.Marshal]::ReleaseComObject($outBook) | Out-Null
    }
    if ($null -ne $excel) {
        $excel.Quit()
        [System.Runtime.InteropServices.Marshal]::ReleaseComObject($excel) | Out-Null
    }
    [GC]::Collect()
    [GC]::WaitForPendingFinalizers()
}