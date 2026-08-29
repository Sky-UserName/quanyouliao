<template>
  <view class="app-page">
    <view class="topbar safe-top"><button class="back" @click="back">‹</button><view class="eyebrow">钱包明细</view><view /></view>
    <view class="container">
      <view class="balance-card gold-card">
        <view><view class="eyebrow">可用余额</view><view class="balance">¥{{ Number(wallet.balance || 0).toFixed(2) }}</view></view>
        <button @click="go('/pages/wallet/topup')">充值</button>
      </view>
      <view class="tabs"><view v-for="tab in tabs" :key="tab.value" :class="{active:active===tab.value}" @click="active=tab.value">{{ tab.label }}</view></view>
      <view v-for="item in filtered" :key="item.transactionNo" class="transaction card">
        <view class="transaction-icon" :class="item.type">{{ item.amount >= 0 ? '+' : '-' }}</view>
        <view class="transaction-main"><view class="transaction-title">{{ item.description || typeText(item.type) }}</view><view class="muted">{{ dateText(item.createdAtUtc) }} · 余额 ¥{{ Number(item.balanceAfter).toFixed(2) }}</view></view>
        <view class="amount" :class="{income:item.amount>0}">{{ item.amount > 0 ? '+' : '' }}{{ Number(item.amount).toFixed(2) }}</view>
      </view>
      <view v-if="!filtered.length" class="empty">暂无钱包明细</view>
    </view>
  </view>
</template>

<script setup>
import { ref, computed, onMounted } from 'vue'
import { useAuthStore } from '../../stores/auth'
import { dateText, go } from '../../utils/format'

const auth=useAuthStore();const wallet=ref({balance:0});const items=ref([]);const active=ref('all')
const tabs=[{value:'all',label:'全部'},{value:'topup',label:'充值'},{value:'purchase',label:'消费'}]
const filtered=computed(()=>active.value==='all'?items.value:items.value.filter(item=>item.type===active.value))
function typeText(type){return type==='topup'?'余额充值':type==='purchase'?'内容消费':'钱包变动'}
async function load(){try{[wallet.value,items.value]=await Promise.all([auth.client().wallet.summary(),auth.client().wallet.transactions()])}catch(error){uni.showToast({title:error.message,icon:'none'})}}
function back(){uni.navigateBack()}
onMounted(load)
</script>

<style scoped>
.back{background:none;color:#a52a2b;font-size:54rpx;line-height:1}.topbar .eyebrow{flex:1;text-align:center}.balance-card{display:flex;align-items:center;justify-content:space-between;padding:26rpx 30rpx;margin:8rpx 0 24rpx}.balance{font-size:56rpx;font-weight:900;margin-top:8rpx}.balance-card button{background:#bd2f2b;color:#ffe4a3;padding:14rpx 28rpx;border-radius:14rpx;font-size:24rpx;font-weight:800}.tabs{display:flex;gap:10rpx;margin-bottom:20rpx;padding:7rpx;background:#f8ded2;border-radius:14rpx}.tabs view{flex:1;height:58rpx;display:flex;align-items:center;justify-content:center;color:#9b7164;font-size:23rpx;border-radius:10rpx}.tabs view.active{background:#fff;color:#bd2f2b;font-weight:900;box-shadow:0 4rpx 12rpx rgba(146,55,30,.08)}.transaction{display:flex;align-items:center;gap:16rpx;padding:20rpx;margin-bottom:14rpx}.transaction-icon{flex:0 0 58rpx;width:58rpx;height:58rpx;border-radius:50%;display:flex;align-items:center;justify-content:center;background:#f8ded2;color:#bd2f2b;font-size:32rpx;font-weight:900}.transaction-icon.topup{background:#fff0bd;color:#b77b20}.transaction-main{min-width:0;flex:1}.transaction-title{font-size:26rpx;font-weight:800;color:#5b2524;white-space:nowrap;overflow:hidden;text-overflow:ellipsis}.transaction-main .muted{font-size:20rpx;margin-top:7rpx}.amount{font-size:28rpx;color:#bd2f2b;font-weight:900}.amount.income{color:#b77b20}
</style>
