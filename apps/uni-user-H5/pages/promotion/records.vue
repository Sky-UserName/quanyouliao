<template>
  <view class="app-page">
    <view class="topbar safe-top"><button class="back" @click="back">‹</button><view class="eyebrow">推广记录</view><view /></view>
    <view class="container">
      <view class="tabs"><view :class="{active:active==='commissions'}" @click="active='commissions'">佣金明细</view><view :class="{active:active==='withdrawals'}" @click="active='withdrawals'">提现记录</view></view>
      <template v-if="active==='commissions'">
        <view v-for="(item,index) in commissions" :key="`${item.sourceOrderId}-${index}`" class="record card">
          <view class="record-head"><view class="record-title">好友消费佣金</view><view class="income">+¥{{ Number(item.commissionAmount).toFixed(2) }}</view></view>
          <view class="record-grid"><text>订单金额</text><text>¥{{ Number(item.orderAmount).toFixed(2) }}</text><text>佣金比例</text><text>{{ Number(item.commissionRate) * 100 }}%</text><text>入账时间</text><text>{{ dateText(item.createdAtUtc) }}</text></view>
        </view>
        <view v-if="!commissions.length" class="empty">暂无佣金记录</view>
      </template>
      <template v-else>
        <view v-for="item in withdrawals" :key="item.requestNo" class="record card">
          <view class="record-head"><view><view class="record-title">{{ methodText(item.method) }}提现</view><view class="record-no">{{ item.requestNo }}</view></view><view class="withdraw-amount">-¥{{ Number(item.amount).toFixed(2) }}</view></view>
          <view class="record-foot"><text>{{ dateText(item.createdAtUtc) }}</text><text class="status" :class="item.status">{{ statusText(item.status) }}</text></view>
          <view v-if="item.reviewNote" class="review-note">审核备注：{{ item.reviewNote }}</view>
        </view>
        <view v-if="!withdrawals.length" class="empty">暂无提现记录</view>
      </template>
    </view>
  </view>
</template>

<script setup>
import { ref, onMounted } from 'vue'
import { onLoad } from '@dcloudio/uni-app'
import { useAuthStore } from '../../stores/auth'
import { dateText } from '../../utils/format'

const auth=useAuthStore();const active=ref('commissions');const commissions=ref([]);const withdrawals=ref([])
onLoad(options=>{if(options?.tab==='withdrawals')active.value='withdrawals'})
function methodText(value){return value==='alipay'?'支付宝':'微信'}
function statusText(value){return value==='approved'?'已通过':value==='rejected'?'已拒绝':value==='paid'?'已打款':'审核中'}
async function load(){try{[commissions.value,withdrawals.value]=await Promise.all([auth.client().promotion.commissions(),auth.client().promotion.withdrawals()])}catch(error){uni.showToast({title:error.message,icon:'none'})}}
function back(){uni.navigateBack()}
onMounted(load)
</script>

<style scoped>
.back{background:none;color:#a52a2b;font-size:54rpx;line-height:1}.topbar .eyebrow{flex:1;text-align:center}.tabs{display:flex;height:78rpx;padding:7rpx;background:#bd2f2b;border-radius:14rpx;margin:8rpx 0 22rpx}.tabs view{flex:1;display:flex;align-items:center;justify-content:center;color:#ffe4a3;font-size:24rpx;border-radius:10rpx}.tabs view.active{background:#ffe4a3;color:#a52a2b;font-weight:900}.record{padding:22rpx;margin-bottom:15rpx}.record-head,.record-foot{display:flex;align-items:center;justify-content:space-between}.record-title{font-size:27rpx;font-weight:900;color:#5b2524}.income{font-size:31rpx;color:#b77b20;font-weight:900}.withdraw-amount{font-size:31rpx;color:#bd2f2b;font-weight:900}.record-no{font-size:20rpx;color:#a7897a;margin-top:7rpx}.record-grid{display:grid;grid-template-columns:1fr auto;gap:10rpx;margin-top:18rpx;padding-top:16rpx;border-top:1rpx solid var(--line);font-size:22rpx;color:#99716b}.record-grid text:nth-child(even){color:#5b2524;text-align:right}.record-foot{margin-top:18rpx;padding-top:14rpx;border-top:1rpx solid var(--line);font-size:21rpx;color:#a7897a}.status{padding:7rpx 15rpx;border-radius:999rpx;background:#fff0bd;color:#ae751f}.status.approved,.status.paid{background:#f8ded2;color:#bd2f2b}.review-note{margin-top:12rpx;padding:12rpx;background:#fff8e7;border-radius:10rpx;color:#99716b;font-size:21rpx}
</style>
