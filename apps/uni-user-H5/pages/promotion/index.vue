<template>
  <view class="app-page promotion-page">
    <view class="promo-head safe-top">
      <view class="topbar"><view><view class="eyebrow">让好运分享出去</view><view class="promo-title">推广中心</view></view><view class="floating">元宝<br /><text>+10%</text></view></view>
      <view class="promo-desc">邀请好友解锁文章，好友每次消费你都能获得佣金</view>
    </view>
    <view class="container promotion-content">
      <view class="account-card card">
        <view class="account-head"><view class="section-title">账户信息</view><view class="detail-link" @click="go('/pages/promotion/records')">查看明细 <text>›</text></view></view>
        <view class="account-stats"><view><view class="account-label">累计佣金(元)</view><view class="account-money">¥{{ Number(data.totalCommission || 0).toFixed(2) }}</view></view><view><view class="account-label">可提现(元)</view><view class="account-money">¥{{ Number(data.availableBalance || 0).toFixed(2) }}</view></view><view><view class="account-label">我的消费(元)</view><view class="account-money">¥{{ Number(data.consumedAmount || 0).toFixed(2) }}</view></view></view>
      </view>

      <view class="section-card card">
        <view class="section-banner function-banner"><view>功能专区 <text>›</text></view></view>
        <view class="function-grid"><view v-for="item in functions" :key="item.label" class="function-item" @click="item.action"><view class="function-icon"><image :src="item.icon" mode="aspectFit" /></view><view>{{ item.label }}</view></view></view>
      </view>

      <button class="withdraw-button" @click="withdraw"><image src="/static/fortune/icons/ingots.webp" mode="aspectFit" />立即提现</button>

      <view class="section-card card realtime-card">
        <view class="section-banner dynamic-banner"><view>实时动态 <text>›</text></view></view>
        <view v-for="(item,index) in commissions" :key="`${item.sourceOrderId}-${index}`" class="commission-row"><view class="commission-avatar">佣</view><view class="commission-main"><view class="commission-title">好友消费返佣</view><view class="commission-desc">订单金额 ¥{{ Number(item.orderAmount || 0).toFixed(2) }} · {{ dateText(item.createdAtUtc) }}</view></view><view class="commission-amount">+¥{{ Number(item.commissionAmount || 0).toFixed(2) }}</view></view>
        <view v-if="!commissions.length" class="dynamic-empty"><image src="/static/fortune/icons/coin.webp" mode="aspectFit" /><view>暂时还没有佣金动态</view><text>分享专属邀请链接，好友消费后将在这里展示</text></view>
      </view>
    </view>
    <BottomNav active="promotion" />
  </view>
</template>

<script setup>
import { ref, onMounted } from 'vue'
import { useAuthStore } from '../../stores/auth'
import { dateText, go } from '../../utils/format'
import BottomNav from '../../components/BottomNav.vue'

const auth=useAuthStore();const data=ref({});const commissions=ref([])
const functions=[
  {label:'邀请海报',icon:'/static/fortune/icons/lucky-bag.webp',action:()=>go('/pages/promotion/poster')},
  {label:'分享明细',icon:'/static/fortune/icons/promotion.webp',action:()=>go('/pages/promotion/records?tab=commissions')},
  {label:'我的团队',icon:'/static/fortune/icons/profile.webp',action:()=>go('/pages/promotion/team')}
]
async function load(){try{[data.value,commissions.value]=await Promise.all([auth.client().promotion.overview(),auth.client().promotion.commissions()])}catch(error){uni.showToast({title:error.message,icon:'none'})}}
function withdraw(){go('/pages/promotion/withdraw')}
onMounted(load)
</script>

<style scoped>
.promotion-page{background-color:#fff6dc}.promo-head{background-image:linear-gradient(110deg,rgba(142,30,37,.94),rgba(142,30,37,.5)),url('/static/fortune/backgrounds/profile-header.webp');background-position:center;background-size:cover;color:#fff4cb;padding-bottom:34rpx}.promo-head .topbar{align-items:flex-start}.promo-title{font-size:52rpx;font-weight:900;margin-top:6rpx}.promo-desc{padding:0 30rpx;color:#ffe2a0;font-size:24rpx;line-height:1.5}.floating{color:#ffe49a;font-weight:900;line-height:1.45;text-align:center;transform:rotate(8deg);font-size:24rpx}.floating text{font-size:28rpx}.promotion-content{padding-top:18rpx}.account-card{padding:24rpx 22rpx;margin-bottom:18rpx;background:#fffaf0}.account-head{display:flex;align-items:center;justify-content:space-between;padding-bottom:18rpx;border-bottom:1rpx solid #f2dfbb}.detail-link{font-size:22rpx;color:#9d7340}.detail-link text{font-size:30rpx;vertical-align:-2rpx;margin-left:4rpx}.account-stats{display:grid;grid-template-columns:repeat(3,1fr);padding-top:20rpx;text-align:center}.account-stats>view{min-width:0;border-right:1rpx solid #f0e0c4}.account-stats>view:last-child{border:0}.account-label{font-size:21rpx;color:#a68765;white-space:nowrap}.account-money{font-size:35rpx;color:#71300f;font-weight:900;margin-top:8rpx;white-space:nowrap}.section-card{overflow:hidden;padding-bottom:20rpx;margin-bottom:18rpx;background:#fffaf0}.section-banner{height:86rpx;display:flex;align-items:center;padding:0 24rpx;color:#fff;font-size:30rpx;font-weight:900}.section-banner text{font-size:40rpx;vertical-align:-3rpx;margin-left:5rpx}.function-banner{background:linear-gradient(105deg,#ff7a52 0%,#ff5940 60%,#ffb458 100%)}.dynamic-banner{background:linear-gradient(105deg,#ff7950 0%,#ff4f39 60%,#ffad43 100%)}.function-grid{display:grid;grid-template-columns:repeat(3,1fr);padding:26rpx 16rpx 8rpx}.function-item{text-align:center;color:#492b23;font-size:24rpx;font-weight:700}.function-icon{width:78rpx;height:78rpx;margin:0 auto 10rpx;border-radius:50%;background:#fff;display:flex;align-items:center;justify-content:center;box-shadow:0 5rpx 14rpx rgba(192,101,28,.1)}.function-icon image{width:52rpx;height:52rpx}.withdraw-button{display:flex;align-items:center;justify-content:center;gap:12rpx;width:100%;height:86rpx;margin:2rpx 0 18rpx;border-radius:16rpx;background:linear-gradient(110deg,#cf3730,#a91d28);color:#ffe8a8;font-size:29rpx;font-weight:900;box-shadow:0 10rpx 20rpx rgba(169,29,40,.2)}.withdraw-button image{width:44rpx;height:44rpx}.withdraw-button::after{border:0}.realtime-card{padding-bottom:10rpx}.commission-row{display:flex;align-items:center;gap:14rpx;padding:18rpx 22rpx;border-bottom:1rpx solid #f3e7d1}.commission-row:last-of-type{border:0}.commission-avatar{flex:0 0 58rpx;width:58rpx;height:58rpx;border-radius:50%;display:flex;align-items:center;justify-content:center;background:#ffe8a8;color:#bf2f2b;font-size:22rpx;font-weight:900}.commission-main{min-width:0;flex:1}.commission-title{font-size:25rpx;color:#4e2a20;font-weight:800}.commission-desc{font-size:20rpx;color:#a68a74;margin-top:7rpx;white-space:nowrap;overflow:hidden;text-overflow:ellipsis}.commission-amount{font-size:27rpx;color:#b6761e;font-weight:900;white-space:nowrap}.dynamic-empty{text-align:center;padding:32rpx 20rpx 24rpx;color:#8e796b}.dynamic-empty image{width:62rpx;height:62rpx;opacity:.72}.dynamic-empty view{font-size:25rpx;color:#5b3d31;font-weight:800;margin-top:8rpx}.dynamic-empty text{display:block;font-size:20rpx;margin-top:8rpx}
</style>
