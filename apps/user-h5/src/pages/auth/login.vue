<template>
  <view class="login-page">
    <image class="login-ingot ingot-a" src="/static/fortune/icons/ingots.webp" mode="aspectFit" />
    <image class="login-ingot ingot-b" src="/static/fortune/icons/coin.webp" mode="aspectFit" />
    <view class="login-mark">全有料</view>
    <view class="login-kicker">LUCKY MARKET</view>
    <view class="fortune-seal">福</view>
    <view class="login-copy">为了更好的服务，请授权用户信息</view>
    <button class="btn btn-primary login-button" :loading="loading" @click="login">微信登录</button>
    <button class="back-button" @click="back">返回</button>
    <view class="login-note">精选内容 · 量力而行 · 理性参与</view>
  </view>
</template>

<script setup>
import { ref } from 'vue'
import { useAuthStore } from '../../stores/auth'
const auth = useAuthStore()
const loading = ref(false)
async function login() {
  loading.value = true
  try { await auth.devLogin('好运用户'); uni.reLaunch({ url: '/pages/home/index' }) }
  catch (error) { uni.showToast({ title: error.message, icon: 'none' }) }
  finally { loading.value = false }
}
function back() { uni.navigateBack({ delta: 1 }) }
</script>

<style scoped>
.login-page { min-height: 100vh; position: relative; overflow: hidden; display: flex; flex-direction: column; align-items: center; padding: 180rpx 54rpx 50rpx; background-color: #fff8e7; background-image: linear-gradient(180deg, rgba(255,248,231,.76), rgba(255,248,231,.93)), url('/static/fortune/backgrounds/profile-header.webp'); background-position: center; background-size: cover; }
.login-mark { color: #b3232b; font-size: 86rpx; font-weight: 900; letter-spacing: 14rpx; text-shadow: 3rpx 3rpx 0 #f3c84f; }
.login-kicker { color: #d79a26; font-weight: 700; letter-spacing: 8rpx; font-size: 22rpx; margin: 14rpx 0 38rpx; }
.fortune-seal { width: 120rpx; height: 120rpx; border-radius: 50%; border: 7rpx solid #d79a26; display: flex; align-items: center; justify-content: center; color: #bf2f2b; font-size: 60rpx; font-weight: 900; background: #ffe5a0; box-shadow: 0 8rpx 22rpx rgba(191,47,43,.16); }
.login-copy { margin-top: 120rpx; color: #b87928; font-size: 29rpx; }
.login-button { width: 100%; margin-top: 42rpx; }
.back-button { background: transparent; color: #99716b; font-size: 26rpx; margin-top: 26rpx; }
.login-note { position: absolute; bottom: 50rpx; color: #bc9b72; font-size: 21rpx; }
.login-ingot { position: absolute; width: 150rpx; height: 150rpx; opacity: .72; pointer-events: none; }.ingot-a { top: 74rpx; left: -22rpx; transform: rotate(-10deg); }.ingot-b { right: -18rpx; bottom: 116rpx; transform: rotate(12deg); }
</style>
