# Fills the support page with realistic history: plays about 80 taps through the real API, so every
# decision comes from the real rules (silent readers and retaps, a double read in one second, reused
# single tickets, 90-minute transfers and expiry, a month of commuting on M-04, Zagreb month edges).
#
# The API must read its clock from $ClockFile, which this script moves before each tap. Use a fresh
# database: the single-use tickets J-02 to J-05 must not be used yet. From the solution directory:
#
#   $env:Demo__ClockFile = "$PWD\clock.txt"
#   dotnet run --project src/Boarding.Api
#   # in a second terminal:
#   ./tools/seed-demo-history.ps1 -ClockFile "$PWD\clock.txt"
#
# Afterwards restart the API without Demo__ClockFile, or new taps keep the last seeded time.
param(
    [string] $ApiUrl = 'http://localhost:5180',
    [Parameter(Mandatory)] [string] $ClockFile
)

$ErrorActionPreference = 'Stop'

function Send-Tap([string] $TicketCode, [string] $VehicleCode, [string] $AtUtc, [string] $Story) {
    Set-Content -Path $ClockFile -Value $AtUtc -NoNewline
    $body = @{ ticketCode = $TicketCode; vehicleCode = $VehicleCode } | ConvertTo-Json -Compress
    $decision = Invoke-RestMethod -Method Post -Uri "$ApiUrl/api/v1/validations" -ContentType 'application/json' -Body $body
    $outcome = if ($decision.allowed) { 'allowed' } else { "declined ($($decision.reason))" }
    '{0}  {1,-5} bus {2,-3} {3,-22} {4}' -f $AtUtc, $TicketCode, $VehicleCode, $outcome, $Story
}

# Single-use tickets (Zagreb is UTC+2 in April).
Send-Tap 'J-02' '17' '2026-04-13T05:58:10Z' 'boards, reader stays silent'
Send-Tap 'J-02' '17' '2026-04-13T05:58:13Z' 'taps again, no beep heard'
Send-Tap 'J-02' '17' '2026-04-13T05:58:16Z' 'third try, driver waves them on'
Send-Tap 'J-03' '6'  '2026-04-13T06:10:00Z' 'card held over the reader...'
Send-Tap 'J-03' '6'  '2026-04-13T06:10:00Z' '...read twice in the same second'
Send-Tap 'J-04' '31' '2026-04-13T06:15:20Z' 'normal ride'
Send-Tap 'J-04' '31' '2026-04-14T06:17:05Z' 'tries to reuse it next day'
Send-Tap 'J-04' '4'  '2026-04-15T06:16:40Z' 'and again on another line'
Send-Tap 'J-05' '9'  '2026-04-13T16:02:30Z' 'first bus'
Send-Tap 'J-05' '12' '2026-04-13T16:40:05Z' 'thought a single ticket allows a transfer'
Send-Tap 'j-07' '17' '2026-04-14T07:20:00Z' 'faulty reader sends lower case'
Send-Tap 'J-99' '6'  '2026-04-14T08:00:45Z' 'code that was never sold'

# 90-minute tickets: unlimited transfers for 90 minutes after the first allowed tap.
Send-Tap 'V-01' '17' '2026-04-13T07:00:00Z' 'starts the 90 minutes'
Send-Tap 'V-01' '17' '2026-04-13T07:00:03Z' 'taps again, reader was slow'
Send-Tap 'V-01' '6'  '2026-04-13T07:35:40Z' 'transfer'
Send-Tap 'V-01' '9'  '2026-04-13T08:20:10Z' 'second transfer, 80 minutes in'
Send-Tap 'V-01' '4'  '2026-04-13T08:31:30Z' '91 minutes in'
Send-Tap 'V-01' '4'  '2026-04-13T08:31:34Z' 'tries once more'
Send-Tap 'V-02' '31' '2026-04-12T15:00:00Z' 'Sunday trip'
Send-Tap 'V-02' '12' '2026-04-12T16:29:50Z' 'ten seconds before the end'
Send-Tap 'V-02' '12' '2026-04-12T16:30:20Z' 'thirty seconds too late'

# Monthly pass for April: the month is Zagreb's, so 00:10 on 1 April local is 22:10 UTC on 31 March.
Send-Tap 'M-04' '17' '2026-03-31T21:50:00Z' 'night bus, 23:50 on 31 March in Zagreb'
Send-Tap 'M-04' '17' '2026-03-31T22:10:00Z' 'same ride, 00:10 on 1 April in Zagreb'
$easterMonday = [datetime]'2026-04-06'
for ($day = [datetime]'2026-04-01'; $day -le [datetime]'2026-04-30'; $day = $day.AddDays(1)) {
    $date = $day.ToString('yyyy-MM-dd')
    $dayNumber = $day.Day
    if ($day.DayOfWeek -eq 'Saturday') {
        Send-Tap 'M-04' '31' ('{0}T09:{1:00}:00Z' -f $date, (10 + $dayNumber)) 'Saturday market'
        continue
    }
    if ($day.DayOfWeek -eq 'Sunday' -or $day -eq $easterMonday) { continue }
    $morning = $day.AddHours(5).AddMinutes(40 + $dayNumber % 9).AddSeconds($dayNumber * 7 % 60)
    Send-Tap 'M-04' '17' $morning.ToString('yyyy-MM-ddTHH:mm:ssZ') 'to work'
    if ($dayNumber % 5 -eq 2) {
        Send-Tap 'M-04' '17' $morning.AddSeconds(3).ToString('yyyy-MM-ddTHH:mm:ssZ') 'reader silent, taps again'
    }
    Send-Tap 'M-04' '6' ('{0}T15:{1:00}:{2:00}Z' -f $date, (5 + $dayNumber % 11), ($dayNumber * 13 % 60)) 'home'
}
Send-Tap 'M-04' '17' '2026-05-04T05:44:12Z' 'forgot to buy the May pass'

# Monthly pass for December.
Send-Tap 'M-12' '17' '2026-04-20T05:47:00Z' 'wrong pass, months too early'
Send-Tap 'M-12' '17' '2026-11-30T22:30:00Z' '23:30 on 30 November in Zagreb'
Send-Tap 'M-12' '17' '2026-11-30T23:05:00Z' '00:05 on 1 December in Zagreb'
