<template>
  <view class="app-page">
    <view class="topbar safe-top"><button class="back" @click="back">‹</button><view class="eyebrow">推广提现</view><view /></view>
    <view class="container">
      <view class="withdraw-balance gold-card"><view class="eyebrow">可提现余额</view><view class="money">¥{{ Number(balance).toFixed(2) }}</view><view class="muted">最低提现 ¥{{ Number(minimum).toFixed(2) }}</view></view>
      <view class="section-title">提现方式</view>
      <view class="method-grid"><view v-for="item in methods" :key="item.value" class="method" :class="{selected:method===item.value}" @click="switchMethod(item.value)"><view class="method-icon">{{ item.icon }}</view><text>{{ item.name }}</text></view></view>

      <view class="form-card card">
        <view class="field-label">真实姓名</view><input v-model="current.realName" class="input" placeholder="请输入收款人真实姓名" maxlength="30" />
        <view class="field-label qr-label">{{ method==='wechat' ? '微信收款码' : '支付宝收款码' }}</view>
        <view class="qr-upload" :class="{filled:current.qrCodeUrl}" @click="chooseQrCode"><image v-if="current.qrCodeUrl" :src="current.qrCodeUrl" mode="aspectFit" /><view v-else><view class="upload-plus">+</view><view>上传收款码</view><text>支持 JPG、PNG、WEBP，最大 5MB</text></view><button v-if="current.qrCodeUrl" class="remove-qr" aria-label="删除收款码" @click.stop="removeQrCode">删除</button></view>
        <template v-if="method==='alipay'"><view class="field-label account-label">支付宝账号</view><input v-model="current.account" class="input" placeholder="请输入支付宝账号" maxlength="80" /></template>
        <view class="field-label amount-label">提现金额</view><view class="amount-input"><input v-model="amount" class="input" type="digit" placeholder="请输入提现金额" /><button @click="amount=balance">全部提现</button></view>
      </view>

      <button class="btn btn-primary submit" :loading="loading || uploading" @click="submit">{{ uploading ? '收款码上传中' : '提交提现申请' }}</button>
      <view class="hint">申请提交后由运营在 1-3 个工作日内审核并线下打款</view>
    </view>
  </view>
</template>

<script setup>
import { computed, onMounted, reactive, ref } from 'vue'
import { useAuthStore } from '../../stores/auth'
import { go } from '../../utils/format'

const auth=useAuthStore();const balance=ref(0);const minimum=ref(100);const amount=ref('');const method=ref('wechat');const loading=ref(false);const uploading=ref(false)
const forms=reactive({wechat:{realName:'',qrCodeUrl:'',account:''},alipay:{realName:'',qrCodeUrl:'',account:''}})
const current=computed(()=>forms[method.value]);const methods=[{value:'wechat',name:'微信',icon:'微'},{value:'alipay',name:'支付宝',icon:'支'}]
async function load(){try{const [overview,profile]=await Promise.all([auth.client().promotion.overview(),auth.client().promotion.withdrawalProfile()]);balance.value=overview.availableBalance||0;minimum.value=overview.minimumWithdrawalAmount||100;forms.wechat.realName=profile.wechat?.realName||'';forms.wechat.qrCodeUrl=profile.wechat?.qrCodeUrl||'';forms.alipay.realName=profile.alipay?.realName||'';forms.alipay.qrCodeUrl=profile.alipay?.qrCodeUrl||'';forms.alipay.account=profile.alipay?.account||''}catch(error){uni.showToast({title:error.message,icon:'none'})}}
function switchMethod(value){method.value=value}
function chooseQrCode(){uni.chooseImage({count:1,sizeType:['compressed'],sourceType:['album','camera'],success:async result=>{const filePath=result.tempFilePaths?.[0];if(!filePath)return;uploading.value=true;try{const response=await auth.client().promotion.uploadQrCode(filePath);current.value.qrCodeUrl=response.url;uni.showToast({title:'收款码已上传',icon:'success'})}catch(error){uni.showToast({title:error.message,icon:'none'})}finally{uploading.value=false}}})}
function removeQrCode(){current.value.qrCodeUrl=''}
async function submit(){const item=current.value;if(!amount.value||Number(amount.value)<=0){uni.showToast({title:'请输入提现金额',icon:'none'});return}if(Number(amount.value)<Number(minimum.value)){uni.showToast({title:`最低提现金额为 ¥${Number(minimum.value).toFixed(2)}`,icon:'none'});return}if(!item.realName.trim()){uni.showToast({title:'请填写真实姓名',icon:'none'});return}if(!item.qrCodeUrl){uni.showToast({title:'请上传收款码',icon:'none'});return}if(method.value==='alipay'&&!item.account.trim()){uni.showToast({title:'请填写支付宝账号',icon:'none'});return}loading.value=true;try{await auth.client().promotion.createWithdrawal({amount:Number(amount.value),method:method.value,realName:item.realName,qrCodeUrl:item.qrCodeUrl,account:method.value==='alipay'?item.account:''});uni.showToast({title:'申请已提交',icon:'success'});setTimeout(()=>go('/pages/promotion/records?tab=withdrawals'),800)}catch(error){uni.showToast({title:error.message,icon:'none'})}finally{loading.value=false}}
function back(){uni.navigateBack()}
onMounted(load)
</script>

<style scoped>
.back{background:none;color:#a52a2b;font-size:54rpx;line-height:1}.topbar .eyebrow{flex:1;text-align:center}.withdraw-balance{padding:28rpx 30rpx;margin:8rpx 0 30rpx}.money{font-size:68rpx;font-weight:900;margin:14rpx 0}.section-title{margin-bottom:18rpx}.method-grid{display:grid;grid-template-columns:repeat(2,1fr);gap:14rpx;margin-bottom:22rpx}.method{height:88rpx;border:2rpx solid #e0ad4c;border-radius:16rpx;background:#fffdf8;color:#8f5f2b;display:flex;align-items:center;justify-content:center;gap:14rpx}.method.selected{background:#fff0bd;border-color:#bf2f2b;color:#bf2f2b}.method-icon{width:48rpx;height:48rpx;border-radius:50%;background:#ffe2a0;display:flex;align-items:center;justify-content:center;font-weight:900}.form-card{padding:24rpx 22rpx;background:#fffaf0}.field-label{font-size:24rpx;color:#6d4334;font-weight:800;margin-bottom:12rpx}.qr-label,.account-label,.amount-label{margin-top:24rpx}.qr-upload{position:relative;min-height:250rpx;border:2rpx dashed #dca63c;border-radius:16rpx;background:#fff8e7;display:flex;align-items:center;justify-content:center;text-align:center;color:#a77b48;font-size:23rpx;overflow:hidden}.qr-upload>image{width:100%;height:250rpx}.qr-upload text{display:block;font-size:19rpx;color:#b59b7c;margin-top:8rpx}.upload-plus{font-size:58rpx;line-height:1;color:#c38a2c;font-weight:300;margin-bottom:8rpx}.remove-qr{position:absolute;right:12rpx;top:12rpx;background:rgba(64,30,20,.72);color:#fff;padding:8rpx 14rpx;border-radius:10rpx;font-size:20rpx}.amount-input{display:flex;align-items:center;gap:12rpx}.amount-input .input{flex:1}.amount-input button{white-space:nowrap;background:#fff0bd;color:#ad7321;padding:15rpx 18rpx;border-radius:12rpx;font-size:22rpx}.submit{margin-top:28rpx}.hint{text-align:center;color:#a58b7c;font-size:21rpx;margin:20rpx 0 30rpx}
</style>
