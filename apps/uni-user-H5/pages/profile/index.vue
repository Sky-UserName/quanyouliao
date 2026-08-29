<template>
  <view class="app-page profile-page">
    <view class="profile-head safe-top">
      <view class="topbar"><view class="eyebrow">我的全有料</view></view>
      <view class="profile-user"><view class="profile-avatar">{{ (auth.user?.nickname || '好')[0] }}</view><view><view class="profile-name">{{ auth.user?.nickname || '好运用户' }}</view><view class="profile-id">ID {{ auth.user?.id?.slice?.(0, 8) || 'QUAN001' }}</view></view></view>
    </view>
    <view class="container profile-content">
      <view class="asset-card gold-card"><view class="asset-item"><view class="eyebrow">可用余额</view><view class="asset-money">¥{{ Number(wallet.balance || 0).toFixed(2) }}</view></view><view class="asset-item promotion-asset"><view class="eyebrow">推广可提现</view><view class="asset-money">¥{{ Number(promotion.availableBalance || 0).toFixed(2) }}</view></view><view class="asset-actions"><button class="asset-btn" @click="go('/pages/wallet/topup')">充值</button><button class="asset-btn withdraw-btn" @click="go('/pages/promotion/withdraw')">提现</button></view></view>
      <view class="menu-list card"><view v-for="item in menus" :key="item.label" class="menu-item" @click="item.action"><image class="menu-icon" :src="item.icon" mode="aspectFit" /><text>{{ item.label }}</text><text class="arrow">›</text></view></view>
      <button class="logout-button" @click="logout">退出登录</button>
      <view class="service-tip">全有料客服在线 · 工作日 09:00-22:00</view>
    </view>
    <BottomNav active="profile" />
  </view>
</template>
<script setup>
import { ref, onMounted } from 'vue'; import { useAuthStore } from '../../stores/auth'; import { go } from '../../utils/format'
import BottomNav from '../../components/BottomNav.vue'
const auth=useAuthStore();const wallet=ref({balance:0});const promotion=ref({availableBalance:0});const menus=[{icon:'/static/fortune/icons/order.webp',label:'我的订单',action:()=>go('/pages/orders/index')},{icon:'/static/fortune/icons/wallet.webp',label:'钱包明细',action:()=>go('/pages/wallet/transactions')},{icon:'/static/fortune/icons/purchased.webp',label:'已购内容',action:()=>go('/pages/purchased/index')},{icon:'/static/fortune/icons/promotion-active.webp',label:'推广中心',action:()=>go('/pages/promotion/index')},{icon:'/static/fortune/icons/customer-service.webp',label:'在线客服',action:()=>go('/pages/service/index')}]
async function load(){try{[wallet.value,promotion.value]=await Promise.all([auth.client().wallet.summary(),auth.client().promotion.overview()])}catch(e){uni.showToast({title:e.message,icon:'none'})}}function logout(){uni.showModal({title:'退出登录',content:'确定退出当前账号吗？',success:async res=>{if(res.confirm){await auth.logout();uni.reLaunch({url:'/pages/auth/login'})}}})};onMounted(load)
</script>
<style scoped>
.profile-head{background-image:linear-gradient(110deg,rgba(142,30,37,.9),rgba(142,30,37,.45)),url('/static/fortune/backgrounds/profile-header.webp');background-position:center;background-size:cover;color:white;padding-bottom:40rpx}
.profile-head .topbar{padding-bottom:28rpx}
.profile-user{display:flex;align-items:center;gap:22rpx;padding:4rpx 30rpx}
.profile-avatar{width:118rpx;height:118rpx;border-radius:50%;background:#ffe5a3;border:6rpx solid #f7c94d;color:#a82a2b;display:flex;align-items:center;justify-content:center;font-weight:900;font-size:50rpx}
.profile-name{font-size:38rpx;font-weight:900}
.profile-id{font-size:22rpx;color:#f8d98b;margin-top:8rpx}
.profile-content{margin-top:-8rpx}
.asset-card{display:grid;grid-template-columns:1fr 1fr auto;gap:16rpx;align-items:center;padding:24rpx 22rpx;margin:0 0 26rpx}
.asset-item{min-width:0}
.promotion-asset{padding-left:16rpx;border-left:1rpx solid rgba(142,30,37,.18)}
.asset-money{font-size:37rpx;font-weight:900;margin-top:8rpx;white-space:nowrap}
.asset-actions{display:flex;flex-direction:column;gap:10rpx}
.asset-btn{min-width:108rpx;padding:11rpx 18rpx;border-radius:12rpx;background:#bd2f2b;color:#ffe4a3;font-size:22rpx;font-weight:800;line-height:1.2}
.withdraw-btn{background:#fff0bd;color:#a52a2b}
.menu-list{overflow:hidden}
.menu-item{height:100rpx;display:flex;align-items:center;padding:0 26rpx;gap:18rpx;border-bottom:1rpx solid var(--line);color:#632f2d;font-size:28rpx}
.menu-item:last-child{border:0}
.menu-icon{width:58rpx;height:58rpx;padding:5rpx;border-radius:18rpx;background:linear-gradient(145deg,#fff3bd,#f5cc67);border:1rpx solid rgba(190,124,28,.28)}
.arrow{margin-left:auto;color:#c89d68;font-size:36rpx}
.logout-button{width:100%;height:82rpx;margin-top:24rpx;border:2rpx solid rgba(191,47,43,.18);border-radius:18rpx;background:rgba(255,255,255,.78);color:#a92b2b;font-size:27rpx;font-weight:800;box-shadow:0 8rpx 20rpx rgba(146,55,30,.06)}
.logout-button:active{background:#f8ded2;transform:translateY(1rpx)}
.service-tip{text-align:center;color:#b59685;font-size:22rpx;margin-top:32rpx}
</style>
