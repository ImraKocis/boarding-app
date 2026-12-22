<script setup lang="ts">
import type { Attempt } from '../api/history'
import { operatorTimeZone } from '../config'

defineProps<{ attempts: Attempt[] }>()

const timeFormat = new Intl.DateTimeFormat('en-GB', {
  dateStyle: 'medium',
  timeStyle: 'medium',
  timeZone: operatorTimeZone,
})

// Known reasons in words; any other non-empty reason is shown as the API sent it.
const reasonLabels: Record<string, string> = {
  used: 'Already used',
  unknown: 'Unknown ticket',
  expired: 'Expired',
  not_yet_valid: 'Not yet valid',
}

function formatTime(atUtc: string): string {
  return timeFormat.format(new Date(atUtc))
}

function describeReason(reason: string | null): string {
  return reason === null ? '' : (reasonLabels[reason] ?? reason)
}
</script>

<template>
  <table class="attempts">
    <thead>
      <tr>
        <th scope="col" class="time-column">Time ({{ operatorTimeZone }})</th>
        <th scope="col" class="vehicle-column">Vehicle</th>
        <th scope="col" class="outcome-column">Outcome</th>
        <th scope="col" class="reason-column">Reason</th>
      </tr>
    </thead>
    <tbody>
      <!-- Two taps can share a time and vehicle; the list is only replaced or extended, so position is a stable key. -->
      <tr v-for="(attempt, position) in attempts" :key="position">
        <td><time :datetime="attempt.atUtc" :title="attempt.atUtc">{{ formatTime(attempt.atUtc) }}</time></td>
        <td>{{ attempt.vehicleCode }}</td>
        <td :class="attempt.allowed ? 'allowed' : 'declined'">{{ attempt.allowed ? 'Allowed' : 'Declined' }}</td>
        <td>{{ describeReason(attempt.reason) }}</td>
      </tr>
    </tbody>
  </table>
</template>
