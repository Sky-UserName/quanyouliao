<template>
  <view class="app-page search-page">
    <view class="search-header safe-top">
      <button class="back-button" aria-label="返回" @click="back">‹</button>
      <view class="search-field">
        <Search :size="21" />
        <input
          v-model="keyword"
          confirm-type="search"
          placeholder="搜索文章或关键词"
          @confirm="submit"
        />
      </view>
      <button class="submit-button" @click="submit">搜索</button>
    </view>

    <view class="container">
      <view class="eyebrow">热门搜索</view>
      <view class="history">
        <view v-for="word in history" :key="word" class="pill" @click="keyword=word;submit()">
          {{ word }}
        </view>
      </view>

      <view v-if="searched" class="section-title result-title">搜索结果</view>
      <view v-for="article in items" :key="article.id" class="article-card card" @click="open(article.id)">
        <view class="article-main">
          <view class="article-title">{{ article.title }}</view>
          <view class="article-summary">{{ article.summary }}</view>
          <view class="article-meta">全有料平台 · {{ article.viewCount || 0 }} 阅读</view>
        </view>
        <view class="article-price">¥{{ Number(article.price).toFixed(0) }}</view>
      </view>
      <view v-if="searched&&!items.length" class="empty">换个关键词试试</view>
    </view>
  </view>
</template>

<script setup>
import { ref } from 'vue'
import { Search } from 'lucide-vue-next'
import { useAuthStore } from '../../stores/auth'
import { go } from '../../utils/format'

const auth = useAuthStore()
const keyword = ref('')
const searched = ref(false)
const items = ref([])
const history = ref(['福彩3D', '快乐8', '杀号定胆', '连中'])

async function submit() {
  if (!keyword.value.trim()) return
  searched.value = true
  try {
    const data = await auth.client().content.articles({ keyword: keyword.value, page: 1, pageSize: 30 })
    items.value = data.items || []
  } catch (error) {
    uni.showToast({ title: error.message, icon: 'none' })
  }
}

function open(id) {
  go(`/pages/article/detail?id=${id}`)
}

function back() {
  uni.navigateBack()
}
</script>

<style scoped>
.search-header {
  display: grid;
  grid-template-columns: 76rpx minmax(0, 1fr) 96rpx;
  align-items: center;
  gap: 12rpx;
  padding: 24rpx 30rpx 20rpx;
}

.back-button,
.submit-button,
.search-field {
  height: 76rpx;
  margin: 0;
  box-sizing: border-box;
}

.back-button,
.submit-button {
  display: flex;
  align-items: center;
  justify-content: center;
  padding: 0;
  border: 2rpx solid rgba(191, 47, 43, .14);
  border-radius: 16rpx;
  background: rgba(255, 255, 255, .58);
  color: #a52a2b;
  line-height: 1;
}

.back-button::after,
.submit-button::after {
  border: 0;
}

.back-button {
  width: 76rpx;
  font-size: 48rpx;
  font-weight: 400;
  padding-bottom: 5rpx;
}

.submit-button {
  width: 96rpx;
  font-size: 24rpx;
  font-weight: 800;
}

.search-field {
  display: flex;
  align-items: center;
  min-width: 0;
  gap: 12rpx;
  padding: 0 20rpx;
  border: 2rpx solid #cf8e36;
  border-radius: 16rpx;
  background: #fffdf8;
  color: #bf2f2b;
  box-shadow: 0 6rpx 16rpx rgba(146, 55, 30, .05);
}

.search-field :deep(svg) {
  flex: 0 0 auto;
}

.search-field input {
  flex: 1;
  min-width: 0;
  height: 72rpx;
  color: #4d2a27;
  font-size: 24rpx;
  line-height: 72rpx;
}

.history { display: flex; gap: 14rpx; flex-wrap: wrap; margin: 18rpx 0 38rpx; }
.result-title { margin-bottom: 20rpx; }
.article-card { padding: 24rpx; margin-bottom: 18rpx; display: flex; justify-content: space-between; gap: 20rpx; }
.article-main { min-width: 0; }
.article-title { font-size: 30rpx; font-weight: 800; color: #5b2524; }
.article-summary { font-size: 23rpx; color: #9b7164; margin-top: 10rpx; }
.article-meta { font-size: 21rpx; color: #b59685; margin-top: 16rpx; }
.article-price { color: #c38422; font-size: 32rpx; font-weight: 900; }
</style>
