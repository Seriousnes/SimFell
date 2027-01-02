<script setup lang="ts">
import type { AppliedOverride } from './simReport'

defineProps<{ overrides: AppliedOverride[] }>()

const lineOf = (overridden: AppliedOverride) => `${overridden.line}=${overridden.amount}`
</script>

<template>
  <section class="override-notice" aria-label="Overridden game values">
    <h3>Overridden game values</h3>
    <pre><code>{{ overrides.map(lineOf).join('\n') }}</code></pre>
  </section>
</template>
