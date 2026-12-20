$ErrorActionPreference = "Stop"
$baseUrl = "http://localhost:5105"
$apiDir  = "C:\Users\nicanor\MantenimientoEquipos\MantenimientoEquipos.Api"

$proc = Start-Process -FilePath "dotnet" -ArgumentList "run --no-build --urls $baseUrl" -WorkingDirectory $apiDir -PassThru -WindowStyle Hidden
$createdOrders = @()

function Get-HttpStatusAndBody([string]$Method, [string]$Uri, [hashtable]$Headers = @{}, [string]$Body = $null) {
    $client = [System.Net.Http.HttpClient]::new()
    try {
        $req = [System.Net.Http.HttpRequestMessage]::new([System.Net.Http.HttpMethod]::new($Method), $Uri)
        foreach ($k in $Headers.Keys) { $req.Headers.TryAddWithoutValidation($k, $Headers[$k]) | Out-Null }
        if ($null -ne $Body) {
            $req.Content = [System.Net.Http.StringContent]::new($Body, [System.Text.Encoding]::UTF8, "application/json")
        }
        $resp = $client.SendAsync($req).GetAwaiter().GetResult()
        $txt  = $resp.Content.ReadAsStringAsync().GetAwaiter().GetResult()
        return @{ Status = [int]$resp.StatusCode; Body = $txt }
    } finally {
        $client.Dispose()
    }
}

try {
    Start-Sleep -Seconds 4

    # Tokens por rol
    $tJefe  = (Invoke-RestMethod -Method Post -Uri "$baseUrl/api/auth/login" -ContentType "application/json" -Body '{"username":"jefe","password":"123456"}').token
    $tAdmin = (Invoke-RestMethod -Method Post -Uri "$baseUrl/api/auth/login" -ContentType "application/json" -Body '{"username":"admin","password":"123456"}').token
    $tOp    = (Invoke-RestMethod -Method Post -Uri "$baseUrl/api/auth/login" -ContentType "application/json" -Body '{"username":"operario","password":"123456"}').token

    $hJefe  = @{ Authorization = "Bearer $tJefe" }
    $hAdmin = @{ Authorization = "Bearer $tAdmin" }
    $hOp    = @{ Authorization = "Bearer $tOp" }

    # P-07: Acceso sin token -> 401
    $r7 = Get-HttpStatusAndBody "GET" "$baseUrl/api/equipos"
    Write-Host "P-07 (Sin token): $($r7.Status) (esperado 401)"
    if ($r7.Status -ne 401) { throw "Fallo P-07" }

    # P-08: Token manipulado -> 401
    $r8 = Get-HttpStatusAndBody "GET" "$baseUrl/api/equipos" @{ Authorization = "Bearer $($tJefe)x" }
    Write-Host "P-08 (Token manipulado): $($r8.Status) (esperado 401)"
    if ($r8.Status -ne 401) { throw "Fallo P-08" }

    # P-09: Rol sin permiso intentando cierre -> 403
    $r9a = Get-HttpStatusAndBody "POST" "$baseUrl/api/ordenes/OC-014/ejecucion" $hAdmin '{"estadoFinal":"Operativo","observaciones":"test"}'
    $r9b = Get-HttpStatusAndBody "POST" "$baseUrl/api/ordenes/OC-014/ejecucion" $hOp    '{"estadoFinal":"Operativo","observaciones":"test"}'
    Write-Host "P-09 (RBAC Admin/Op -> ejecucion): $($r9a.Status) / $($r9b.Status) (esperado 403/403)"
    if ($r9a.Status -ne 403 -or $r9b.Status -ne 403) { throw "Fallo P-09" }

    # P-04: Detenido sin observaciones -> 400 OBSERVACION_REQUERIDA
    $r4 = Get-HttpStatusAndBody "POST" "$baseUrl/api/ordenes/OC-014/ejecucion" $hJefe '{"estadoFinal":"Detenido","observaciones":"   "}'
    Write-Host "P-04 (Detenido sin obs): $($r4.Status) $($r4.Body)"
    if ($r4.Status -ne 400 -or $r4.Body -notmatch "OBSERVACION_REQUERIDA") { throw "Fallo P-04" }

    # P-05: Estado invalido -> 400 ESTADO_INVALIDO
    $r5 = Get-HttpStatusAndBody "POST" "$baseUrl/api/ordenes/OC-014/ejecucion" $hJefe '{"estadoFinal":"EnProceso","observaciones":"x"}'
    Write-Host "P-05 (Estado invalido): $($r5.Status) $($r5.Body)"
    if ($r5.Status -ne 400 -or $r5.Body -notmatch "ESTADO_INVALIDO") { throw "Fallo P-05" }

    # P-06: Orden inexistente -> 404 ORDEN_NO_ENCONTRADA
    $r6 = Get-HttpStatusAndBody "POST" "$baseUrl/api/ordenes/OC-99999/ejecucion" $hJefe '{"estadoFinal":"Operativo","observaciones":"x"}'
    Write-Host "P-06 (Orden inexistente): $($r6.Status) $($r6.Body)"
    if ($r6.Status -ne 404 -or $r6.Body -notmatch "ORDEN_NO_ENCONTRADA") { throw "Fallo P-06" }

    # P-03: 5 incidencias concurrentes usando SeqCodigoOrden
    $jobsInc = 1..5 | ForEach-Object {
        $codEq = "SOLD-01"
        Start-Job -ScriptBlock {
            param($u, $tk, $eq)
            $c = [System.Net.Http.HttpClient]::new()
            $req = [System.Net.Http.HttpRequestMessage]::new([System.Net.Http.HttpMethod]::Post, "$u/api/incidencias")
            $req.Headers.TryAddWithoutValidation("Authorization", "Bearer $tk") | Out-Null
            $req.Content = [System.Net.Http.StringContent]::new("{`"codigoEquipo`":`"$eq`",`"tipoFalla`":`"Electrica`",`"descripcion`":`"Prueba presion P-03`"}", [System.Text.Encoding]::UTF8, "application/json")
            $resp = $c.SendAsync($req).GetAwaiter().GetResult()
            $body = $resp.Content.ReadAsStringAsync().GetAwaiter().GetResult()
            $c.Dispose()
            return @{ Status = [int]$resp.StatusCode; Body = $body }
        } -ArgumentList $baseUrl, $tJefe, $codEq
    }
    $resInc = $jobsInc | Wait-Job | Receive-Job
    $jobsInc | Remove-Job
    $okInc = @($resInc | Where-Object { $_.Status -eq 201 })
    foreach ($x in $okInc) {
        $obj = $x.Body | ConvertFrom-Json
        $createdOrders += $obj.codigoOrden
    }
    Write-Host "P-03 (5 incidencias concurrentes): $($okInc.Count)/5 creadas ($($createdOrders -join ', '))"
    if ($okInc.Count -ne 5 -or ($createdOrders | Select-Object -Unique).Count -ne 5) { throw "Fallo P-03" }

    # P-01: 10 cierres simultaneos sobre la primera orden creada (UPDLOCK + HOLDLOCK)
    $targetOrden = $createdOrders[0]
    $jobsCierre = 1..10 | ForEach-Object {
        Start-Job -ScriptBlock {
            param($u, $tk, $ord)
            $c = [System.Net.Http.HttpClient]::new()
            $req = [System.Net.Http.HttpRequestMessage]::new([System.Net.Http.HttpMethod]::Post, "$u/api/ordenes/$ord/ejecucion")
            $req.Headers.TryAddWithoutValidation("Authorization", "Bearer $tk") | Out-Null
            $req.Content = [System.Net.Http.StringContent]::new('{"estadoFinal":"Operativo","observaciones":"Cierre concurrente P-01"}', [System.Text.Encoding]::UTF8, "application/json")
            $resp = $c.SendAsync($req).GetAwaiter().GetResult()
            $c.Dispose()
            return [int]$resp.StatusCode
        } -ArgumentList $baseUrl, $tJefe, $targetOrden
    }
    $resCierre = $jobsCierre | Wait-Job | Receive-Job
    $jobsCierre | Remove-Job
    $cnt200 = @($resCierre | Where-Object { $_ -eq 200 }).Count
    $cnt409 = @($resCierre | Where-Object { $_ -eq 409 }).Count
    Write-Host "P-01 (10 cierres simultaneos sobre $targetOrden): 200=$cnt200, 409=$cnt409 (esperado 200=1, 409=9)"
    if ($cnt200 -ne 1 -or $cnt409 -ne 9) { throw "Fallo P-01" }

    # P-02: Verificar CHECK constraint / rollback en SQL Server
    $p2 = sqlcmd -S "(localdb)\MSSQLLocalDB" -d MantenimientoEquiposDB -h -1 -Q "
    BEGIN TRY
        BEGIN TRAN;
        UPDATE dbo.OrdenesTrabajo SET EstadoOrden = 'EstadoIlegal' WHERE CodigoOrden = '$targetOrden';
        COMMIT;
    END TRY
    BEGIN CATCH
        IF @@TRANCOUNT > 0 ROLLBACK;
        SELECT 'ROLLBACK_OK';
    END CATCH
    "
    Write-Host "P-02 (CHECK + Rollback ACID): $($p2 -join ' ')"

    # P-10: 50 lecturas concurrentes
    $jobsRead = 1..50 | ForEach-Object {
        Start-Job -ScriptBlock {
            param($u, $tk)
            $c = [System.Net.Http.HttpClient]::new()
            $req = [System.Net.Http.HttpRequestMessage]::new([System.Net.Http.HttpMethod]::Get, "$u/api/equipos")
            $req.Headers.TryAddWithoutValidation("Authorization", "Bearer $tk") | Out-Null
            $resp = $c.SendAsync($req).GetAwaiter().GetResult()
            $c.Dispose()
            return [int]$resp.StatusCode
        } -ArgumentList $baseUrl, $tJefe
    }
    $resRead = $jobsRead | Wait-Job | Receive-Job
    $jobsRead | Remove-Job
    $okRead = @($resRead | Where-Object { $_ -eq 200 }).Count
    Write-Host "P-10 (50 lecturas concurrentes): $okRead/50 con 200 OK"
    if ($okRead -ne 50) { throw "Fallo P-10" }

    Write-Host "TODAS LAS PRUEBAS DE PRESION PASARON CORRECTAMENTE."
}
finally {
    # Limpiar datos sinteticos de prueba
    if ($createdOrders.Count -gt 0) {
        $inList = ($createdOrders | ForEach-Object { "'$_'" }) -join ","
        sqlcmd -S "(localdb)\MSSQLLocalDB" -d MantenimientoEquiposDB -Q "
        DELETE FROM dbo.HistorialMantenimiento WHERE OrdenId IN (SELECT OrdenId FROM dbo.OrdenesTrabajo WHERE CodigoOrden IN ($inList));
        DELETE FROM dbo.OrdenesTrabajo WHERE CodigoOrden IN ($inList);
        UPDATE dbo.Equipos SET Inoperativo = 0 WHERE Codigo = 'SOLD-01';
        " | Out-Null
    }
    if ($proc -and !$proc.HasExited) { Stop-Process -Id $proc.Id -Force }
}
