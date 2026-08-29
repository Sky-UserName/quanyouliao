<template>
  <view class="app-page">
    <view class="topbar safe-top"><button class="back" @click="back">‹</button><view class="eyebrow">精选专辑</view><view /></view>
    <view v-if="album" class="container">
      <view class="album-hero gold-card">
        <image src="/static/fortune/icons/lucky-bag.webp" mode="aspectFit" />
        <view class="hero-main"><view class="album-title">{{ album.name }}</view><view class="album-desc">{{ album.description }}</view><view class="album-term">{{ album.validityDays }} 天有效 · 共 {{ album.articles?.length || 0 }} 篇</view></view>
      </view>
      <view v-if="album.isUnlocked" class="entitlement"><view class="entitlement-icon">✓</view><view><view>专辑已开通</view><view class="muted">{{ album.expiresAtUtc ? `有效期至 ${dateText(album.expiresAtUtc)}` : '长期有效' }}</view></view></view>
      <view v-else class="purchase card"><view><view class="purchase-label">专辑价格</view><view class="purchase-price">¥{{ Number(album.price).toFixed(2) }}</view></view><button class="btn btn-primary" @click="showPay=true">立即开通</button></view>
      <view class="section-head"><view class="section-title">专辑内容</view><view>{{ album.articles?.length || 0 }} 篇</view></view>
      <view v-for="(article,index) in album.articles" :key="article.id" class="article-row card" @click="openArticle(article.id)">
        <view class="article-index">{{ String(index + 1).padStart(2, '0') }}</view>
        <view class="article-main"><view class="article-title">{{ article.title }}</view><view class="article-summary">{{ article.summary }}</view></view>
        <view class="article-action">{{ album.isUnlocked ? '阅读 ›' : '待解锁' }}</view>
      </view>
      <view v-if="!album.articles?.length" class="empty">专辑内容正在准备中</view>
    </view>
    <view v-else class="empty">正在加载专辑...</view>

    <view v-if="showPay" class="modal-mask" @click="closePay">
      <view class="pay-modal card" @click.stop>
        <view class="modal-head"><view class="section-title">开通专辑</view><button class="modal-close" aria-label="关闭支付弹窗" @click="closePay"><X :size="22" /></button></view><view class="pay-amount">¥{{ Number(album?.price || 0).toFixed(2) }}</view>
        <view v-for="option in methods" :key="option.value" class="pay-option" :class="{selected:method===option.value}" @click="method=option.value"><view class="pay-icon">{{ option.icon }}</view><view><view class="pay-name">{{ option.name }}</view><view class="muted">{{ option.desc }}</view></view><view class="radio">{{ method===option.value ? '✓' : '' }}</view></view>
        <view v-if="method==='balance'" class="balance-line">当前余额 ¥{{ Number(balance).toFixed(2) }}<text v-if="balance < album.price" @click="toTopup">去充值</text></view>
        <button class="btn btn-primary" :loading="paying" @click="pay">确认支付</button>
      </view>
    </view>
  </view>
</template>

<script setup>
import { ref, onMounted } from 'vue'
import { onLoad } from '@dcloudio/uni-app'
import { X } from 'lucide-vue-next'
import { useAuthStore } from '../../stores/auth'
import { dateText, go } from '../../utils/format'

const auth=useAuthStore();const album=ref(null);const albumId=ref('');const balance=ref(0);const showPay=ref(false);const method=ref('balance');const paying=ref(false)
const methods=[{value:'balance',name:'余额支付',icon:'¥',desc:'使用全有料余额'},{value:'wechat',name:'微信支付',icon:'微',desc:'微信安全支付'},{value:'alipay',name:'支付宝',icon:'支',desc:'支付宝快捷支付'}]
onLoad(options=>{albumId.value=options?.id||''})
async function load(){try{const [detail,wallet]=await Promise.all([auth.client().content.album(albumId.value),auth.client().wallet.summary()]);album.value=detail;balance.value=wallet.balance??0}catch(error){uni.showToast({title:error.message,icon:'none'})}}
function openArticle(id){if(!album.value.isUnlocked){uni.showToast({title:'开通专辑后即可阅读',icon:'none'});return}go(`/pages/article/detail?id=${id}`)}
function closePay(){showPay.value=false}
function toTopup(){closePay();go('/pages/wallet/topup')}
async function pay(){paying.value=true;try{const order=await auth.client().commerce.createOrder({productId:album.value.productId,paymentMethod:method.value});await auth.client().commerce.pay(order.orderNo,method.value);if(method.value!=='balance')await auth.client().payments.devComplete(order.orderNo);showPay.value=false;uni.showToast({title:'专辑已开通',icon:'success'});await load()}catch(error){uni.showToast({title:error.message,icon:'none'})}finally{paying.value=false}}
function back(){uni.navigateBack()}
onMounted(load)
</script>

<style scoped>
.back{background:none;color:#a52a2b;font-size:54rpx;line-height:1}.topbar .eyebrow{flex:1;text-align:center}.album-hero{display:flex;align-items:center;gap:22rpx;padding:28rpx;margin:8rpx 0 20rpx}.album-hero image{flex:0 0 112rpx;width:112rpx;height:112rpx}.hero-main{min-width:0}.album-title{font-size:34rpx;line-height:1.3;font-weight:900}.album-desc{font-size:22rpx;line-height:1.5;margin-top:8rpx}.album-term{font-size:21rpx;margin-top:11rpx;font-weight:800}.entitlement{display:flex;align-items:center;gap:14rpx;padding:18rpx 22rpx;margin-bottom:30rpx;border:1rpx solid rgba(191,47,43,.15);border-radius:16rpx;background:#f8ded2;color:#a52a2b;font-size:25rpx;font-weight:800}.entitlement-icon{width:48rpx;height:48rpx;border-radius:50%;display:flex;align-items:center;justify-content:center;background:#bd2f2b;color:#ffe4a3}.entitlement .muted{font-size:20rpx;margin-top:5rpx}.purchase{display:flex;align-items:center;justify-content:space-between;padding:22rpx;margin-bottom:30rpx}.purchase-label{font-size:21rpx;color:#99716b}.purchase-price{font-size:42rpx;color:#bd2f2b;font-weight:900;margin-top:4rpx}.purchase .btn{width:220rpx;min-height:72rpx;font-size:24rpx}.section-head{display:flex;justify-content:space-between;align-items:center;margin-bottom:16rpx}.section-head>view:last-child{font-size:21rpx;color:#a7897a}.article-row{display:flex;align-items:center;gap:16rpx;padding:20rpx;margin-bottom:14rpx}.article-index{flex:0 0 52rpx;color:#d29a37;font-size:25rpx;font-weight:900}.article-main{min-width:0;flex:1}.article-title{font-size:27rpx;font-weight:800;color:#5b2524}.article-summary{font-size:21rpx;color:#99716b;white-space:nowrap;overflow:hidden;text-overflow:ellipsis;margin-top:7rpx}.article-action{flex:0 0 78rpx;text-align:right;color:#bd2f2b;font-size:21rpx;font-weight:800}.modal-mask{position:fixed;inset:0;background:rgba(50,15,12,.52);display:flex;align-items:flex-end;z-index:20}.pay-modal{width:100%;padding:30rpx;border-radius:28rpx 28rpx 0 0}.modal-head{display:flex;align-items:center;justify-content:space-between;min-height:64rpx}.modal-close{display:flex;align-items:center;justify-content:center;width:64rpx;height:64rpx;margin:0;padding:0;border-radius:50%;background:#f8ded2;color:#a52a2b;line-height:1}.modal-close::after{border:0}.pay-amount{font-size:52rpx;color:#bd2f2b;font-weight:900;margin:16rpx 0 22rpx}.pay-option{display:flex;align-items:center;gap:16rpx;padding:20rpx 0;border-bottom:1rpx solid var(--line)}.pay-option.selected .pay-name{color:#bd2f2b;font-weight:800}.pay-icon{width:58rpx;height:58rpx;border-radius:50%;display:flex;align-items:center;justify-content:center;background:#ffe4a3;color:#b8731c;font-weight:900}.pay-name{font-size:27rpx}.radio{margin-left:auto;width:40rpx;height:40rpx;border-radius:50%;border:2rpx solid #d79a26;text-align:center;line-height:36rpx;color:#bf2f2b}.balance-line{font-size:23rpx;color:#99716b;padding:20rpx 0}.balance-line text{color:#bf2f2b;font-weight:800;margin-left:18rpx}
</style>
