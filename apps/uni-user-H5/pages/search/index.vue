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
      <view v-else-if="searched&&items.length" class="load-state">{{ hasMore ? '上拉加载更多' : '已经到底了' }}</view>
    </view>
  </view>
</template>

<script setup>
import { ref, onMounted } from 'vue'
import { onReachBottom } from '@dcloudio/uni-app'
import { Search } from 'lucide-vue-next'
import { useAuthStore } from '../../stores/auth'
import { go } from '../../utils/format'

const auth = useAuthStore()
const keyword = ref('')
const searched = ref(false)
const items = ref([])
const historyKey = 'quanyouliao-search-history'
const history = ref([])
const page = ref(1)
const pageSize = 10
const total = ref(0)
const hasMore = ref(true)
const loading = ref(false)

async function submit(reset = true) {
  if (!keyword.value.trim()) return
  if (loading.value || (!reset && !hasMore.value)) return
  if (reset) { page.value = 1; items.value = []; hasMore.value = true }
  searched.value = true
  loading.value = true
  try {
    const term = keyword.value.trim()
    history.value = [term, ...history.value.filter(item => item !== term)].slice(0, 8)
    uni.setStorageSync(historyKey, JSON.stringify(history.value))
    const data = await auth.client().content.articles({ keyword: term, page: page.value, pageSize })
    const rows = data.items || []
    items.value = reset ? rows : [...items.value, ...rows]
    total.value = data.total || 0
    hasMore.value = items.value.length < total.value
    if (hasMore.value) page.value += 1
  } catch (error) {
    uni.showToast({ title: error.message, icon: 'none' })
  } finally { loading.value = false }
}

function open(id) {
  go(`/pages/article/detail?id=${id}`)
}

function back() {
  uni.navigateBack()
}
onMounted(() => {
  try { history.value = JSON.parse(uni.getStorageSync(historyKey) || '[]') } catch { history.value = [] }
})
onReachBottom(() => submit(false))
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
.load-state { text-align: center; padding: 20rpx 0 8rpx; color: #b59685; font-size: 22rpx; }
</style>
