<script setup>
import { onLaunch } from '@dcloudio/uni-app'
import { useAuthStore } from './stores/auth'

onLaunch(() => {
  useAuthStore().hydrate()
})
</script>

<style>
page {
  min-height: 100%;
}
</style>

