[CmdletBinding()]
param(
    [Parameter(Mandatory, Position = 0)]
    [ValidateSet(
        'Health',
        'Capabilities',
        'Servers',
        'Online',
        'Accounts',
        'Logs',
        'Items',
        'Monsters',
        'Audit',
        'CreateAccount',
        'SetAccountState',
        'SetAccountPassword',
        'CreateCharacter',
        'AddCharacterItem',
        'RemoveCharacterItem',
        'DropItem',
        'GiveMoney',
        'Summon',
        'Teleport',
        'Broadcast',
        'Disconnect',
        'ServerStart',
        'ServerStop',
        'ServerRestart',
        'SetServerCapacity',
        'Events',
        'StartEvent',
        'SetEventEnabled',
        'SetEventSchedule',
        'Plugins',
        'GetPlugInConfig',
        'SetPlugInEnabled',
        'SetPlugInConfig'
    )]
    [string] $Command,

    [string] $Character,
    [string] $Query,
    [int] $Limit = 25,
    [int] $Offset = 0,
    [string] $LogLevel,
    [string] $LoginName,
    [SecureString] $Password,
    [string] $Email,
    [SecureString] $SecurityCode,
    [ValidateSet('normal', 'banned')]
    [string] $AccountState,
    [int] $ServerId,
    [string] $CharacterName,
    [string] $CharacterClassName,
    [int] $CharacterClassNumber,
    [int] $CharacterLevel = 1,
    [int] $Resets = 0,
    [int] $LevelUpPoints = 0,
    [ValidateSet('normal', 'gameMaster')]
    [string] $CharacterStatus = 'normal',
    [string] $Storage = 'Inventory',
    [int] $ItemGroup,
    [int] $ItemNumber,
    [int] $Level,
    [int] $Durability = 255,
    [switch] $Skill,
    [switch] $Luck,
    [int] $OptionLevel,
    [int] $ExcellentMask,
    [int] $AncientDiscriminator,
    [int] $AncientBonusLevel = 1,
    [int] $WingOption,
    [int] $TargetSlot = -1,
    [string] $ItemId,
    [string] $Amount,
    [ValidateSet('add', 'set')]
    [string] $Mode = 'add',
    [int] $MonsterNumber,
    [int] $Count = 1,
    [ValidateRange(0, 10)]
    [int] $DropRadius = 1,
    [int] $Radius = 3,
    [bool] $ActiveAi = $true,
    [int] $MapNumber,
    [int] $X,
    [int] $Y,
    [string] $Message,
    [int] $MaximumPlayers,
    [string] $EventKey,
    [string] $TypeId,
    [bool] $Enabled,
    [string[]] $Times,
    [ValidateSet('Monday', 'Tuesday', 'Wednesday', 'Thursday', 'Friday', 'Saturday', 'Sunday')]
    [string[]] $Days,
    [double] $DurationMinutes,
    [string] $StartMessage,
    [string] $EndMessage,
    [double] $Multiplier,
    [string] $ConfigJson,
    [string] $ConfigPath,
    [switch] $DryRun,
    [string] $Reason,
    [string] $IdempotencyKey,
    [SecureString] $OperatorToken,
    [string] $BaseUrl = 'http://127.0.0.1:8082'
)

$ErrorActionPreference = 'Stop'
$providedParameters = @{}
foreach ($parameterName in $PSBoundParameters.Keys) {
    $providedParameters[$parameterName] = $true
}

function ConvertFrom-SecureValue {
    param([SecureString] $Value)

    if ($null -eq $Value) {
        return $null
    }

    $pointer = [Runtime.InteropServices.Marshal]::SecureStringToBSTR($Value)
    try {
        return [Runtime.InteropServices.Marshal]::PtrToStringBSTR($pointer)
    }
    finally {
        [Runtime.InteropServices.Marshal]::ZeroFreeBSTR($pointer)
    }
}

function Get-ConfiguredToken {
    param([SecureString] $ExplicitToken)

    if ($null -ne $ExplicitToken) {
        return ConvertFrom-SecureValue $ExplicitToken
    }

    $repositoryRoot = (Resolve-Path (Join-Path $PSScriptRoot '..\..')).Path
    $secretsPath = Join-Path $repositoryRoot 'OpenMU\deploy\all-in-one\.env.mucontrol'
    if (-not (Test-Path -LiteralPath $secretsPath)) {
        throw "MuControl secrets are missing. Run scripts/management/Initialize-MuControl.ps1 first."
    }

    $tokenLine = Get-Content -LiteralPath $secretsPath |
        Where-Object { $_ -like 'MUCONTROL_OPERATOR_TOKEN=*' } |
        Select-Object -First 1

    if ([string]::IsNullOrWhiteSpace($tokenLine)) {
        throw "MUCONTROL_OPERATOR_TOKEN is missing from $secretsPath."
    }

    return $tokenLine.Substring('MUCONTROL_OPERATOR_TOKEN='.Length)
}

function Assert-Value {
    param(
        [bool] $Condition,
        [string] $Message
    )

    if (-not $Condition) {
        throw $Message
    }
}

function Assert-ParameterBound {
    param(
        [string] $Name,
        [string] $Message
    )

    Assert-Value $providedParameters.ContainsKey($Name) $Message
}

function Get-CanonicalUnsigned64 {
    param(
        [string] $Value,
        [string] $Name,
        [bool] $AllowZero
    )

    Assert-Value (-not [string]::IsNullOrEmpty($Value)) "$Name requires a decimal value."
    Assert-Value ($Value -match '^(?:0|[1-9][0-9]{0,19})$') "$Name must be a canonical unsigned 64-bit decimal string."

    [UInt64] $parsedValue = 0
    Assert-Value ([UInt64]::TryParse($Value, [Globalization.NumberStyles]::None, [Globalization.CultureInfo]::InvariantCulture, [ref]$parsedValue)) "$Name must be between 0 and 18446744073709551615."
    if (-not $AllowZero) {
        Assert-Value ($parsedValue -gt 0) "$Name must be greater than zero for add mode."
    }

    return $Value
}

function Invoke-ApiRequest {
    param(
        [string] $Method,
        [string] $Path,
        [object] $Body,
        [bool] $Mutation,
        [bool] $Authenticated = $false
    )

    $uri = $BaseUrl.TrimEnd('/') + $Path
    $parameters = @{
        Uri = $uri
        Method = $Method
        Headers = @{
            Accept = 'application/json'
        }
    }

    if ($Mutation -or $Authenticated) {
        $token = Get-ConfiguredToken $OperatorToken
        $parameters.Headers.Authorization = "Bearer $token"
    }

    if ($Mutation) {
        $normalizedReason = if ($null -eq $Reason) { '' } else { $Reason.Trim() }
        Assert-Value ($normalizedReason.Length -ge 3 -and $normalizedReason.Length -le 200) 'Mutating commands require -Reason with 3-200 characters.'
        $key = if ([string]::IsNullOrWhiteSpace($IdempotencyKey)) {
            [Guid]::NewGuid().ToString()
        }
        else {
            $IdempotencyKey
        }
        $parsedKey = [Guid]::Empty
        Assert-Value ([Guid]::TryParse($key, [ref]$parsedKey)) '-IdempotencyKey must be a UUID.'

        $parameters.Headers['Idempotency-Key'] = $key
        $parameters.Headers['X-MuControl-Reason'] = $normalizedReason
        $parameters.ContentType = 'application/json'
        $parameters.Body = $Body | ConvertTo-Json -Depth 12 -Compress
    }

    try {
        return Invoke-RestMethod @parameters
    }
    catch {
        $requestError = $_
        $responseBody = $null
        if ($null -ne $requestError.Exception.Response) {
            try {
                $response = $requestError.Exception.Response
                if ($null -ne $response.Content) {
                    $responseBody = $response.Content.ReadAsStringAsync().GetAwaiter().GetResult()
                }
                elseif ($response.PSObject.Methods.Name -contains 'GetResponseStream') {
                    $stream = $response.GetResponseStream()
                    $reader = New-Object System.IO.StreamReader($stream)
                    try {
                        $responseBody = $reader.ReadToEnd()
                    }
                    finally {
                        $reader.Dispose()
                        $stream.Dispose()
                    }
                }
            }
            catch {
                $responseBody = $null
            }
        }

        if ([string]::IsNullOrWhiteSpace($responseBody) -and
            -not [string]::IsNullOrWhiteSpace($requestError.ErrorDetails.Message)) {
            $responseBody = $requestError.ErrorDetails.Message
        }

        $errorResult = [ordered]@{
            ok = $false
            command = $Command
            uri = $uri
            error = $requestError.Exception.Message
            response = $responseBody
        }
        $errorResult | ConvertTo-Json -Depth 12
        exit 1
    }
}

try {
    $validatedBaseUri = $null
    Assert-Value ([Uri]::TryCreate($BaseUrl, [UriKind]::Absolute, [ref]$validatedBaseUri)) '-BaseUrl must be an absolute URL.'
    Assert-Value ($validatedBaseUri.Scheme -in @('http', 'https')) '-BaseUrl must use HTTP or HTTPS.'
    Assert-Value $validatedBaseUri.IsLoopback '-BaseUrl must target localhost or a loopback IP so the operator token cannot be sent to another host.'
    Assert-Value ([string]::IsNullOrEmpty($validatedBaseUri.UserInfo)) '-BaseUrl must not contain credentials.'

    $result = switch ($Command) {
        'Health' {
            Invoke-ApiRequest 'GET' '/api/v1/health' $null $false
        }
        'Capabilities' {
            Invoke-ApiRequest 'GET' '/api/v1/meta/capabilities' $null $false
        }
        'Servers' {
            Invoke-ApiRequest 'GET' '/api/v1/servers' $null $false
        }
        'Online' {
            Invoke-ApiRequest 'GET' '/api/v1/players/online' $null $false
        }
        'Accounts' {
            Assert-Value ($Limit -ge 1 -and $Limit -le 100) 'Accounts requires -Limit between 1 and 100.'
            Assert-Value ($Offset -ge 0) 'Accounts requires a non-negative -Offset.'
            $encoded = [Uri]::EscapeDataString($Query)
            Invoke-ApiRequest 'GET' "/api/v1/accounts?query=$encoded&offset=$Offset&limit=$Limit" $null $false $true
        }
        'Logs' {
            Assert-Value ($Limit -ge 1 -and $Limit -le 500) 'Logs requires -Limit between 1 and 500.'
            $encodedQuery = [Uri]::EscapeDataString($Query)
            $encodedLevel = [Uri]::EscapeDataString($LogLevel)
            Invoke-ApiRequest 'GET' "/api/v1/logs?limit=$Limit&level=$encodedLevel&query=$encodedQuery" $null $false $true
        }
        'Items' {
            Assert-Value ($Limit -ge 1 -and $Limit -le 50) 'Items requires -Limit between 1 and 50.'
            $encoded = [Uri]::EscapeDataString($Query)
            Invoke-ApiRequest 'GET' "/api/v1/catalog/items?query=$encoded&limit=$Limit" $null $false
        }
        'Monsters' {
            Assert-Value ($Limit -ge 1 -and $Limit -le 50) 'Monsters requires -Limit between 1 and 50.'
            $encoded = [Uri]::EscapeDataString($Query)
            Invoke-ApiRequest 'GET' "/api/v1/catalog/monsters?query=$encoded&limit=$Limit" $null $false
        }
        'Audit' {
            Assert-Value ($Limit -ge 1 -and $Limit -le 500) 'Audit requires -Limit between 1 and 500.'
            $path = "/api/v1/audit?limit=$Limit"
            if (-not [string]::IsNullOrWhiteSpace($IdempotencyKey)) {
                $parsedKey = [Guid]::Empty
                Assert-Value ([Guid]::TryParse($IdempotencyKey, [ref]$parsedKey)) 'Audit -IdempotencyKey must be a UUID.'
                $encodedKey = [Uri]::EscapeDataString($IdempotencyKey)
                $path += "&idempotencyKey=$encodedKey"
            }

            Invoke-ApiRequest 'GET' $path $null $false $true
        }
        'CreateAccount' {
            Assert-Value (-not [string]::IsNullOrWhiteSpace($LoginName)) 'CreateAccount requires -LoginName.'
            Assert-Value ($LoginName.Length -le 10) 'CreateAccount requires -LoginName with at most 10 characters.'
            Assert-Value ($null -ne $Password) 'CreateAccount requires -Password as a SecureString. Use Read-Host -AsSecureString.'
            $plainPassword = ConvertFrom-SecureValue $Password
            $plainSecurityCode = ConvertFrom-SecureValue $SecurityCode
            Assert-Value ($plainPassword.Length -ge 8 -and $plainPassword.Length -le 20) 'CreateAccount requires -Password with 8-20 characters.'
            Invoke-ApiRequest 'POST' '/api/v1/accounts' @{
                loginName = $LoginName
                password = $plainPassword
                email = $Email
                securityCode = $plainSecurityCode
                dryRun = [bool]$DryRun
            } $true
        }
        'SetAccountState' {
            Assert-Value (-not [string]::IsNullOrWhiteSpace($LoginName)) 'SetAccountState requires -LoginName.'
            Assert-ParameterBound 'AccountState' 'SetAccountState requires -AccountState normal or banned.'
            $encodedLogin = [Uri]::EscapeDataString($LoginName)
            Invoke-ApiRequest 'POST' "/api/v1/accounts/$encodedLogin/state" @{
                state = $AccountState
                dryRun = [bool]$DryRun
            } $true
        }
        'SetAccountPassword' {
            Assert-Value (-not [string]::IsNullOrWhiteSpace($LoginName)) 'SetAccountPassword requires -LoginName.'
            Assert-Value ($null -ne $Password) 'SetAccountPassword requires -Password as a SecureString. Use Read-Host -AsSecureString.'
            $plainPassword = ConvertFrom-SecureValue $Password
            Assert-Value ($plainPassword.Length -ge 8 -and $plainPassword.Length -le 20) 'SetAccountPassword requires -Password with 8-20 characters.'
            $encodedLogin = [Uri]::EscapeDataString($LoginName)
            Invoke-ApiRequest 'POST' "/api/v1/accounts/$encodedLogin/password" @{
                password = $plainPassword
                dryRun = [bool]$DryRun
            } $true
        }
        'CreateCharacter' {
            Assert-Value (-not [string]::IsNullOrWhiteSpace($LoginName)) 'CreateCharacter requires -LoginName.'
            Assert-Value (-not [string]::IsNullOrWhiteSpace($CharacterName)) 'CreateCharacter requires -CharacterName.'
            Assert-Value (-not [string]::IsNullOrWhiteSpace($CharacterClassName) -or $providedParameters.ContainsKey('CharacterClassNumber')) 'CreateCharacter requires -CharacterClassName or -CharacterClassNumber.'
            Invoke-ApiRequest 'POST' '/api/v1/actions/create-character' @{
                loginName = $LoginName
                characterName = $CharacterName
                characterClassName = $CharacterClassName
                characterClassNumber = if ($providedParameters.ContainsKey('CharacterClassNumber')) { $CharacterClassNumber } else { $null }
                level = $CharacterLevel
                resets = $Resets
                levelUpPoints = $LevelUpPoints
                characterStatus = $CharacterStatus
                dryRun = [bool]$DryRun
            } $true
        }
        'AddCharacterItem' {
            Assert-Value (-not [string]::IsNullOrWhiteSpace($Character)) 'AddCharacterItem requires -Character.'
            Assert-ParameterBound 'ItemGroup' 'AddCharacterItem requires -ItemGroup.'
            Assert-ParameterBound 'ItemNumber' 'AddCharacterItem requires -ItemNumber.'
            Invoke-ApiRequest 'POST' '/api/v1/actions/add-character-item' @{
                targetCharacter = $Character
                storage = $Storage
                itemGroup = $ItemGroup
                itemNumber = $ItemNumber
                level = $Level
                durability = $Durability
                count = $Count
                skill = [bool]$Skill
                luck = [bool]$Luck
                optionLevel = $OptionLevel
                excellentMask = $ExcellentMask
                ancientDiscriminator = $AncientDiscriminator
                ancientBonusLevel = $AncientBonusLevel
                wingOption = $WingOption
                targetSlot = if ($TargetSlot -ge 0) { $TargetSlot } else { $null }
                dryRun = [bool]$DryRun
            } $true
        }
        'RemoveCharacterItem' {
            Assert-Value (-not [string]::IsNullOrWhiteSpace($Character)) 'RemoveCharacterItem requires -Character.'
            Assert-Value (-not [string]::IsNullOrWhiteSpace($ItemId)) 'RemoveCharacterItem requires -ItemId.'
            $parsedItemId = [Guid]::Empty
            Assert-Value ([Guid]::TryParse($ItemId, [ref]$parsedItemId)) '-ItemId must be a UUID.'
            Invoke-ApiRequest 'POST' '/api/v1/actions/remove-character-item' @{
                targetCharacter = $Character
                storage = $Storage
                itemId = $ItemId
                dryRun = [bool]$DryRun
            } $true
        }
        'DropItem' {
            Assert-Value (-not [string]::IsNullOrWhiteSpace($Character)) 'DropItem requires -Character.'
            Assert-ParameterBound 'ItemGroup' 'DropItem requires -ItemGroup.'
            Assert-ParameterBound 'ItemNumber' 'DropItem requires -ItemNumber.'
            Invoke-ApiRequest 'POST' '/api/v1/actions/drop-item-near-player' @{
                targetCharacter = $Character
                itemGroup = $ItemGroup
                itemNumber = $ItemNumber
                level = $Level
                durability = $Durability
                count = $Count
                skill = [bool]$Skill
                luck = [bool]$Luck
                optionLevel = $OptionLevel
                excellentMask = $ExcellentMask
                ancientDiscriminator = $AncientDiscriminator
                ancientBonusLevel = $AncientBonusLevel
                radius = $DropRadius
                dryRun = [bool]$DryRun
            } $true
        }
        'GiveMoney' {
            Assert-Value (-not [string]::IsNullOrWhiteSpace($Character)) 'GiveMoney requires -Character.'
            Assert-ParameterBound 'Amount' 'GiveMoney requires -Amount.'
            $canonicalAmount = Get-CanonicalUnsigned64 $Amount '-Amount' ($Mode -eq 'set')
            Invoke-ApiRequest 'POST' '/api/v1/actions/give-money' @{
                targetCharacter = $Character
                amount = $canonicalAmount
                mode = $Mode
                dryRun = [bool]$DryRun
            } $true
        }
        'Summon' {
            Assert-Value (-not [string]::IsNullOrWhiteSpace($Character)) 'Summon requires -Character.'
            Assert-ParameterBound 'MonsterNumber' 'Summon requires -MonsterNumber.'
            Invoke-ApiRequest 'POST' '/api/v1/actions/summon-monster' @{
                targetCharacter = $Character
                monsterNumber = $MonsterNumber
                count = $Count
                activeAi = $ActiveAi
                radius = $Radius
                dryRun = [bool]$DryRun
            } $true
        }
        'Teleport' {
            Assert-Value (-not [string]::IsNullOrWhiteSpace($Character)) 'Teleport requires -Character.'
            Assert-ParameterBound 'MapNumber' 'Teleport requires -MapNumber.'
            Assert-ParameterBound 'X' 'Teleport requires -X.'
            Assert-ParameterBound 'Y' 'Teleport requires -Y.'
            Invoke-ApiRequest 'POST' '/api/v1/actions/teleport' @{
                targetCharacter = $Character
                mapNumber = $MapNumber
                x = $X
                y = $Y
                dryRun = [bool]$DryRun
            } $true
        }
        'Broadcast' {
            Assert-Value (-not [string]::IsNullOrWhiteSpace($Message)) 'Broadcast requires -Message.'
            Invoke-ApiRequest 'POST' '/api/v1/actions/broadcast' @{
                message = $Message
                dryRun = [bool]$DryRun
            } $true
        }
        'Disconnect' {
            Assert-Value (-not [string]::IsNullOrWhiteSpace($Character)) 'Disconnect requires -Character.'
            Invoke-ApiRequest 'POST' '/api/v1/actions/disconnect' @{
                targetCharacter = $Character
                dryRun = [bool]$DryRun
            } $true
        }
        'ServerStart' {
            Assert-ParameterBound 'ServerId' 'ServerStart requires -ServerId.'
            Assert-Value ($ServerId -ge 0) 'ServerStart requires a non-negative -ServerId.'
            $dryRunValue = ([bool]$DryRun).ToString().ToLowerInvariant()
            Invoke-ApiRequest 'POST' "/api/v1/servers/$ServerId/start?dryRun=$dryRunValue" $null $true
        }
        'ServerStop' {
            Assert-ParameterBound 'ServerId' 'ServerStop requires -ServerId.'
            Assert-Value ($ServerId -ge 0) 'ServerStop requires a non-negative -ServerId.'
            $dryRunValue = ([bool]$DryRun).ToString().ToLowerInvariant()
            Invoke-ApiRequest 'POST' "/api/v1/servers/$ServerId/stop?dryRun=$dryRunValue" $null $true
        }
        'ServerRestart' {
            Assert-ParameterBound 'ServerId' 'ServerRestart requires -ServerId.'
            Assert-Value ($ServerId -ge 0) 'ServerRestart requires a non-negative -ServerId.'
            $dryRunValue = ([bool]$DryRun).ToString().ToLowerInvariant()
            Invoke-ApiRequest 'POST' "/api/v1/servers/$ServerId/restart?dryRun=$dryRunValue" $null $true
        }
        'SetServerCapacity' {
            Assert-ParameterBound 'ServerId' 'SetServerCapacity requires -ServerId.'
            Assert-Value ($ServerId -ge 0) 'SetServerCapacity requires a non-negative -ServerId.'
            Assert-ParameterBound 'MaximumPlayers' 'SetServerCapacity requires -MaximumPlayers.'
            Assert-Value ($MaximumPlayers -ge 1 -and $MaximumPlayers -le 32767) 'SetServerCapacity requires -MaximumPlayers between 1 and 32767.'
            Invoke-ApiRequest 'POST' "/api/v1/servers/$ServerId/capacity" @{
                maximumPlayers = $MaximumPlayers
                dryRun = [bool]$DryRun
            } $true
        }
        'Events' {
            # Lists the mini games and invasions that can be force-started, and the server ids on
            # which each is currently active. Use the returned "key" (a GUID) with StartEvent.
            Invoke-ApiRequest 'GET' '/api/v1/events' $null $false
        }
        'StartEvent' {
            Assert-Value (-not [string]::IsNullOrWhiteSpace($EventKey)) 'StartEvent requires -EventKey (the "key" GUID returned by the Events command).'
            $parsedEventKey = [Guid]::Empty
            Assert-Value ([Guid]::TryParse($EventKey, [ref]$parsedEventKey)) '-EventKey must be a UUID, as returned by the Events command.'
            if ($providedParameters.ContainsKey('ServerId')) {
                Assert-Value ($ServerId -ge 0) 'StartEvent requires a non-negative -ServerId when provided.'
            }
            $encodedEventKey = [Uri]::EscapeDataString($EventKey)
            Invoke-ApiRequest 'POST' "/api/v1/events/$encodedEventKey/start" @{
                serverId = if ($providedParameters.ContainsKey('ServerId')) { $ServerId } else { $null }
                dryRun = [bool]$DryRun
            } $true
        }
        'SetEventEnabled' {
            Assert-Value (-not [string]::IsNullOrWhiteSpace($EventKey)) 'SetEventEnabled requires -EventKey (the "key" GUID returned by the Events command).'
            $parsedEventKey = [Guid]::Empty
            Assert-Value ([Guid]::TryParse($EventKey, [ref]$parsedEventKey)) '-EventKey must be a UUID.'
            Assert-ParameterBound 'Enabled' 'SetEventEnabled requires -Enabled $true or -Enabled $false.'
            $encodedEventKey = [Uri]::EscapeDataString($EventKey)
            Invoke-ApiRequest 'POST' "/api/v1/events/$encodedEventKey/enabled" @{
                enabled = $Enabled
                dryRun = [bool]$DryRun
            } $true
        }
        'SetEventSchedule' {
            Assert-Value (-not [string]::IsNullOrWhiteSpace($EventKey)) 'SetEventSchedule requires -EventKey (the "key" GUID returned by the Events command).'
            $parsedEventKey = [Guid]::Empty
            Assert-Value ([Guid]::TryParse($EventKey, [ref]$parsedEventKey)) '-EventKey must be a UUID.'
            Assert-Value ($providedParameters.ContainsKey('Times') -or
                $providedParameters.ContainsKey('Days') -or
                $providedParameters.ContainsKey('DurationMinutes') -or
                $providedParameters.ContainsKey('StartMessage') -or
                $providedParameters.ContainsKey('EndMessage') -or
                $providedParameters.ContainsKey('Multiplier')) 'SetEventSchedule requires at least one of -Times, -Days, -DurationMinutes, -StartMessage, -EndMessage or -Multiplier.'
            if ($providedParameters.ContainsKey('DurationMinutes')) {
                Assert-Value ($DurationMinutes -ge 1 -and $DurationMinutes -le 1440) '-DurationMinutes must be between 1 and 1440.'
            }
            if ($providedParameters.ContainsKey('Multiplier')) {
                Assert-Value ($Multiplier -ge 1 -and $Multiplier -le 21) '-Multiplier must be between 1 and 21.'
            }

            # Times and days are UTC, matching how the server evaluates schedules.
            $encodedEventKey = [Uri]::EscapeDataString($EventKey)
            Invoke-ApiRequest 'POST' "/api/v1/events/$encodedEventKey/schedule" @{
                times = if ($providedParameters.ContainsKey('Times')) { @($Times) } else { $null }
                daysOfWeek = if ($providedParameters.ContainsKey('Days')) { @($Days) } else { $null }
                durationMinutes = if ($providedParameters.ContainsKey('DurationMinutes')) { $DurationMinutes } else { $null }
                startMessage = if ($providedParameters.ContainsKey('StartMessage')) { $StartMessage } else { $null }
                endMessage = if ($providedParameters.ContainsKey('EndMessage')) { $EndMessage } else { $null }
                multiplier = if ($providedParameters.ContainsKey('Multiplier')) { $Multiplier } else { $null }
                dryRun = [bool]$DryRun
            } $true
        }
        'Plugins' {
            # Lists every plugin of the running servers. Filter client-side, e.g.:
            #   ... -Command Plugins | ConvertFrom-Json | Where-Object { $_.name -like '*Invasion*' }
            Invoke-ApiRequest 'GET' '/api/v1/plugins' $null $false
        }
        'GetPlugInConfig' {
            Assert-Value (-not [string]::IsNullOrWhiteSpace($TypeId)) 'GetPlugInConfig requires -TypeId (the "typeId" GUID returned by the Plugins command).'
            $parsedTypeId = [Guid]::Empty
            Assert-Value ([Guid]::TryParse($TypeId, [ref]$parsedTypeId)) '-TypeId must be a UUID.'
            $encodedTypeId = [Uri]::EscapeDataString($TypeId)
            Invoke-ApiRequest 'GET' "/api/v1/plugins/$encodedTypeId/configuration" $null $false
        }
        'SetPlugInEnabled' {
            Assert-Value (-not [string]::IsNullOrWhiteSpace($TypeId)) 'SetPlugInEnabled requires -TypeId (the "typeId" GUID returned by the Plugins command).'
            $parsedTypeId = [Guid]::Empty
            Assert-Value ([Guid]::TryParse($TypeId, [ref]$parsedTypeId)) '-TypeId must be a UUID.'
            Assert-ParameterBound 'Enabled' 'SetPlugInEnabled requires -Enabled $true or -Enabled $false.'
            $encodedTypeId = [Uri]::EscapeDataString($TypeId)
            Invoke-ApiRequest 'POST' "/api/v1/plugins/$encodedTypeId/enabled" @{
                enabled = $Enabled
                dryRun = [bool]$DryRun
            } $true
        }
        'SetPlugInConfig' {
            Assert-Value (-not [string]::IsNullOrWhiteSpace($TypeId)) 'SetPlugInConfig requires -TypeId (the "typeId" GUID returned by the Plugins command).'
            $parsedTypeId = [Guid]::Empty
            Assert-Value ([Guid]::TryParse($TypeId, [ref]$parsedTypeId)) '-TypeId must be a UUID.'
            Assert-Value (-not ([string]::IsNullOrWhiteSpace($ConfigJson) -and [string]::IsNullOrWhiteSpace($ConfigPath))) 'SetPlugInConfig requires -ConfigJson or -ConfigPath.'
            Assert-Value ([string]::IsNullOrWhiteSpace($ConfigJson) -or [string]::IsNullOrWhiteSpace($ConfigPath)) 'Specify only one of -ConfigJson or -ConfigPath.'

            $configuration = $ConfigJson
            if (-not [string]::IsNullOrWhiteSpace($ConfigPath)) {
                Assert-Value (Test-Path -LiteralPath $ConfigPath) "-ConfigPath '$ConfigPath' does not exist."
                $configuration = Get-Content -LiteralPath $ConfigPath -Raw
            }

            # Fail locally on malformed JSON rather than round-tripping to the server for it.
            try {
                $null = $configuration | ConvertFrom-Json
            }
            catch {
                throw "The configuration is not valid JSON: $($_.Exception.Message)"
            }

            $encodedTypeId = [Uri]::EscapeDataString($TypeId)
            Invoke-ApiRequest 'POST' "/api/v1/plugins/$encodedTypeId/configuration" @{
                configuration = $configuration
                dryRun = [bool]$DryRun
            } $true
        }
    }
}
catch {
    [ordered]@{
        ok = $false
        command = $Command
        error = $_.Exception.Message
    } | ConvertTo-Json -Depth 12
    exit 2
}

if ($result -is [System.Array]) {
    $normalizedArray = @($result | ForEach-Object { $_ })
    ConvertTo-Json -InputObject $normalizedArray -Depth 12
}
else {
    ConvertTo-Json -InputObject $result -Depth 12
}
