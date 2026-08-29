<template>
  <view class="app-page">
    <view class="topbar safe-top"><button class="back" @click="back">‹</button><view class="eyebrow">我的团队</view><view /></view>
    <view class="container"><view class="team-summary gold-card"><view><view class="eyebrow">团队人数</view><view class="team-count">{{ items.length }}</view></view><view class="muted">好友消费后可获得佣金</view></view><view v-for="item in items" :key="item.id" class="team-row card"><view class="team-avatar">{{ (item.nickname || '友')[0] }}</view><view class="team-main"><view class="team-name">{{ item.nickname || '好运用户' }}</view><view class="muted">加入于 {{ dateText(item.boundAtUtc) }}</view></view><view class="pill" :class="{active:item.status==='consumed'}">{{ item.status==='consumed' ? '已消费' : '已注册' }}</view></view><view v-if="!items.length" class="empty">还没有团队成员，先去邀请好友吧</view></view>
  </view>
</template>

<script setup>
import { ref, onMounted } from 'vue'
import { useAuthStore } from '../../stores/auth'
import { dateText } from '../../utils/format'
const auth=useAuthStore();const items=ref([])
async function load(){try{items.value=await auth.client().promotion.invites()}catch(error){uni.showToast({title:error.message,icon:'none'})}}
function back(){uni.navigateBack()}
onMounted(load)
</script>

<style scoped>
.back{background:none;color:#a52a2b;font-size:54rpx;line-height:1}.topbar .eyebrow{flex:1;text-align:center}.team-summary{display:flex;align-items:flex-end;justify-content:space-between;padding:26rpx 30rpx;margin:8rpx 0 24rpx}.team-count{font-size:64rpx;font-weight:900;margin-top:8rpx}.team-summary .muted{color:#8e1e25;font-size:22rpx}.team-row{display:flex;align-items:center;gap:16rpx;padding:20rpx;margin-bottom:14rpx}.team-avatar{flex:0 0 66rpx;width:66rpx;height:66rpx;display:flex;align-items:center;justify-content:center;border-radius:50%;background:#fff0bd;border:3rpx solid #f5c84b;color:#a52a2b;font-size:28rpx;font-weight:900}.team-main{flex:1;min-width:0}.team-name{font-size:27rpx;font-weight:800;color:#5b2524}.team-main .muted{margin-top:6rpx}.pill{display:inline-flex;align-items:center;padding:8rpx 18rpx;border-radius:999rpx;font-size:22rpx;background:#fff0bd;color:#bd7a21}.pill.active{background:#f8ded2;color:#bd2f2b}
</style>
