<template>
  <view class="app-page poster-page">
    <view class="topbar safe-top"><button class="back" @click="back">‹</button><view class="eyebrow">邀请海报</view><button class="share" @click="share">分享</button></view>
    <view class="container">
      <view class="poster-card">
        <image class="poster-bg" src="/static/fortune/backgrounds/home-hero.webp" mode="aspectFill" />
        <view class="poster-overlay"><view class="poster-kicker">全有料 · 好运市集</view><view class="poster-title">邀请好友<br /><text>一起看精选</text></view><view class="poster-copy">好友解锁内容，你获得消费佣金</view><view class="poster-footer"><view><view class="poster-code-label">我的专属邀请码</view><view class="poster-code">{{ auth.user?.referralCode || 'QL202608' }}</view></view><image v-if="qrUrl" class="invite-qr" :src="qrUrl" mode="aspectFit" /></view></view>
      </view>
      <view class="poster-note card"><view class="section-title">分享说明</view><view>把邀请码或邀请链接分享给好友，好友注册并购买内容后，佣金会自动进入你的推广账户。</view></view>
      <button class="btn btn-primary share-button" @click="share">复制邀请信息</button>
      <button class="btn save-button" @click="saveQr">保存邀请二维码</button>
    </view>
  </view>
</template>

<script setup>
import { ref, onMounted } from 'vue'
import qrcode from 'qrcode-generator'
import { useAuthStore } from '../../stores/auth'
const auth=useAuthStore()
const qrUrl=ref('')
function inviteLink(){const code=auth.user?.referralCode||'QL202608';return `${location.origin}/#/pages/auth/login?referralCode=${encodeURIComponent(code)}`}
function share(){const code=auth.user?.referralCode||'QL202608';uni.setClipboardData({data:`全有料邀请链接：${inviteLink()}\n邀请码：${code}`,success:()=>uni.showToast({title:'邀请链接已复制',icon:'success'})})}
function saveQr(){if(!qrUrl.value)return;const anchor=document.createElement('a');anchor.href=qrUrl.value;anchor.download=`全有料邀请二维码-${auth.user?.referralCode||'invite'}.png`;anchor.click()}
function back(){uni.navigateBack()}
onMounted(()=>{const qr=qrcode(0,'M');qr.addData(inviteLink());qr.make();qrUrl.value=qr.createDataURL(7,4)})
</script>

<style scoped>
.back,.share{background:none;color:#a52a2b;font-weight:800}.back{font-size:54rpx;line-height:1}.topbar .eyebrow{flex:1;text-align:center}.poster-card{position:relative;overflow:hidden;min-height:700rpx;border-radius:24rpx;background:#7f1b22;box-shadow:0 14rpx 30rpx rgba(115,32,24,.18)}.poster-bg{position:absolute;inset:0;width:100%;height:100%;opacity:.45}.poster-overlay{position:relative;min-height:700rpx;padding:54rpx 38rpx;color:#fff3c1;background:linear-gradient(180deg,rgba(98,14,23,.34),rgba(98,14,23,.9));box-sizing:border-box}.poster-kicker{font-size:24rpx;letter-spacing:3rpx}.poster-title{font-size:54rpx;line-height:1.3;font-weight:900;margin-top:70rpx}.poster-title text{color:#ffd66e}.poster-copy{font-size:25rpx;margin-top:24rpx}.poster-footer{display:flex;align-items:flex-end;justify-content:space-between;gap:24rpx;margin-top:84rpx}.poster-code-label{font-size:21rpx;color:#ffe6a3}.poster-code{display:inline-block;margin-top:10rpx;padding:10rpx 18rpx;border:2rpx solid #f6c94c;border-radius:10rpx;color:#ffe8a8;font-size:30rpx;font-weight:900;letter-spacing:3rpx}.invite-qr{flex:0 0 176rpx;width:176rpx;height:176rpx;border:10rpx solid #fff8e7;border-radius:8rpx;background:#fff8e7}.poster-note{padding:24rpx;margin-top:20rpx;color:#755249;font-size:23rpx;line-height:1.65}.poster-note .section-title{margin-bottom:10rpx}.share-button{margin-top:20rpx}.save-button{width:100%;margin-top:14rpx;border:2rpx solid #bd2f2b;background:#fff8e7;color:#a52a2b;font-size:25rpx;font-weight:800}.save-button::after{border:0}
</style>
