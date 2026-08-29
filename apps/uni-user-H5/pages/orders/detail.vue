<template>
  <view class="app-page">
    <view class="topbar safe-top"><button class="back" @click="back">‹</button><view class="eyebrow">订单详情</view><view /></view>
    <view v-if="order" class="container">
      <view class="status-card gold-card"><view><view class="status-title">{{ statusText(order.status) }}</view><view class="status-desc">{{ order.status==='paid' ? '内容权益已发放' : '请完成支付后查看内容' }}</view></view><view class="status-amount">¥{{ Number(order.totalAmount).toFixed(2) }}</view></view>
      <view class="section-title">商品信息</view>
      <view class="detail-card card"><view v-for="item in order.items" :key="item.productId" class="product"><view><view class="product-name">{{ item.productName }}</view><view class="muted">{{ productTypeText(item.productType) }} · 数量 {{ item.quantity }}</view></view><view class="product-price">¥{{ Number(item.unitPrice).toFixed(2) }}</view></view></view>
      <view class="section-title info-title">订单信息</view>
      <view class="detail-card card info"><view><text>订单编号</text><text>{{ order.orderNo }}</text></view><view><text>支付方式</text><text>{{ methodText(order.paymentMethod) }}</text></view><view><text>创建时间</text><text>{{ dateText(order.createdAtUtc) }}</text></view><view v-if="order.paidAtUtc"><text>支付时间</text><text>{{ dateText(order.paidAtUtc) }}</text></view></view>
      <template v-if="order.status!=='paid'"><view class="section-title info-title">选择支付方式</view><view class="methods"><view v-for="item in methods" :key="item.value" :class="{active:method===item.value}" @click="method=item.value">{{ item.name }}</view></view><button class="btn btn-primary pay" :loading="paying" @click="pay">立即支付 ¥{{ Number(order.totalAmount).toFixed(2) }}</button></template>
    </view>
    <view v-else class="empty">正在加载订单...</view>
  </view>
</template>

<script setup>
import { ref, onMounted } from 'vue'
import { onLoad } from '@dcloudio/uni-app'
import { useAuthStore } from '../../stores/auth'
import { dateText } from '../../utils/format'

const auth=useAuthStore();const order=ref(null);const orderNo=ref('');const method=ref('balance');const paying=ref(false)
const methods=[{value:'balance',name:'余额'},{value:'wechat',name:'微信'},{value:'alipay',name:'支付宝'}]
onLoad(options=>{orderNo.value=options?.orderNo||''})
function statusText(value){return value==='paid'?'支付成功':value==='paying'?'等待支付':'待支付'}
function methodText(value){return value==='balance'?'余额支付':value==='wechat'?'微信支付':value==='alipay'?'支付宝':'未选择'}
function productTypeText(value){return value==='article'?'单篇文章':value==='album'?'内容专辑':value==='recharge'?'余额充值':'商品'}
async function load(){try{order.value=await auth.client().commerce.order(orderNo.value);method.value=order.value.paymentMethod||'balance'}catch(error){uni.showToast({title:error.message,icon:'none'})}}
async function pay(){paying.value=true;try{await auth.client().commerce.pay(order.value.orderNo,method.value);if(method.value!=='balance')await auth.client().payments.devComplete(order.value.orderNo);uni.showToast({title:'支付成功',icon:'success'});await load()}catch(error){uni.showToast({title:error.message,icon:'none'})}finally{paying.value=false}}
function back(){uni.navigateBack()}
onMounted(load)
</script>

<style scoped>
.back{background:none;color:#a52a2b;font-size:54rpx;line-height:1}.topbar .eyebrow{flex:1;text-align:center}.status-card{display:flex;align-items:center;justify-content:space-between;padding:28rpx 30rpx;margin:8rpx 0 32rpx}.status-title{font-size:38rpx;font-weight:900}.status-desc{font-size:21rpx;margin-top:8rpx}.status-amount{font-size:42rpx;font-weight:900}.detail-card{padding:8rpx 22rpx;margin-top:16rpx}.product{display:flex;align-items:center;justify-content:space-between;gap:20rpx;padding:20rpx 0;border-bottom:1rpx solid var(--line)}.product:last-child{border:0}.product-name{font-size:27rpx;font-weight:800;color:#5b2524}.product .muted{font-size:21rpx;margin-top:7rpx}.product-price{font-size:28rpx;color:#c38422;font-weight:900}.info-title{margin-top:30rpx}.info view{display:flex;justify-content:space-between;gap:20rpx;padding:17rpx 0;font-size:22rpx;border-bottom:1rpx solid var(--line)}.info view:last-child{border:0}.info text:first-child{color:#99716b}.info text:last-child{text-align:right;color:#5b2524;word-break:break-all}.methods{display:grid;grid-template-columns:repeat(3,1fr);gap:12rpx;margin-top:16rpx}.methods view{height:70rpx;display:flex;align-items:center;justify-content:center;border:2rpx solid #e0ad4c;border-radius:13rpx;background:#fffdf8;color:#8f5f2b;font-size:23rpx}.methods view.active{background:#fff0bd;border-color:#bf2f2b;color:#bf2f2b;font-weight:900}.pay{margin-top:22rpx}
</style>
