<template>
  <view class="app-page">
    <view class="category-header safe-top">
      <view class="eyebrow">探索更多</view>
      <view class="title-row">
        <view class="brand">{{ mode === 'album' ? '专辑' : '分类' }}</view>
        <button class="search-button" aria-label="搜索文章" @click="search"><Search :size="24" /></button>
      </view>
    </view>
    <view class="container">
      <view v-if="mode === 'article'" class="filter-bar">
        <view v-for="tab in tabs" :key="tab.id" class="pill" :class="{active: active === tab.id}" @click="selectCategory(tab.id)">{{ tab.name }}</view>
      </view>
      <view v-if="mode === 'article'" class="sort-bar">
        <view class="sort-option" :class="{ active: sort === 'latest' }" @click="selectSort('latest')">最新发布</view>
        <view class="sort-option" :class="{ active: sort === 'hot' }" @click="selectSort('hot')">热门优先</view>
      </view>
      <template v-if="mode === 'article'">
        <view v-for="article in items" :key="article.id" class="article-card card" @click="openArticle(article.id)">
          <view class="article-main">
            <view class="article-tag">{{ article.isHot ? '本周热门' : '最新发布' }}</view>
            <view class="article-title">{{ article.title }}</view>
            <view class="article-summary">{{ article.summary }}</view>
            <view class="article-meta"><text>全有料平台</text><text>{{ article.purchaseCount }} 人已购</text></view>
          </view>
          <view class="article-price">¥{{ Number(article.price).toFixed(0) }}<text>查看详情</text></view>
        </view>
      </template>
      <template v-else>
        <view class="album-intro">一次开通，在有效期内阅读整套精选内容</view>
        <view v-for="album in items" :key="album.id" class="album-card card" @click="openAlbum(album.id)">
          <view class="album-cover"><image src="/static/fortune/icons/lucky-bag.webp" mode="aspectFit" /></view>
          <view class="album-main">
            <view class="album-title">{{ album.name }}</view>
            <view class="album-description">{{ album.description }}</view>
            <view class="album-term">有效期 {{ album.validityDays }} 天</view>
          </view>
          <view class="album-price">¥{{ Number(album.price).toFixed(0) }}<text>查看</text></view>
        </view>
      </template>
      <view v-if="!loading && !items.length" class="empty">没有找到内容</view>
      <view v-if="loading" class="empty">正在加载内容...</view>
      <view v-else-if="mode === 'article' && items.length" class="load-state">{{ hasMore ? '上拉加载更多' : '已经到底了' }}</view>
    </view>
    <BottomNav active="content" />
  </view>
</template>

<script setup>
import { ref, onMounted } from 'vue'
import { onLoad, onReachBottom } from '@dcloudio/uni-app'
import { Search } from 'lucide-vue-next'
import { useAuthStore } from '../../stores/auth'
import { go } from '../../utils/format'
import BottomNav from '../../components/BottomNav.vue'

const auth = useAuthStore()
const tabs = ref([{ id: '', name: '全部', slug: '' }])
const active = ref('')
const items = ref([])
const mode = ref('article')
const requestedCategory = ref('')
const loading = ref(false)
const sort = ref('latest')
const page = ref(1)
const total = ref(0)
const pageSize = 10
const hasMore = ref(true)

onLoad((options) => {
  mode.value = options?.type === 'album' ? 'album' : 'article'
  requestedCategory.value = options?.category || ''
})

async function load(reset = true) {
  if (loading.value || (!reset && !hasMore.value)) return
  if (reset) { page.value = 1; items.value = []; hasMore.value = true }
  loading.value = true
  try {
    if (mode.value === 'album') {
      items.value = await auth.client().content.albums()
      return
    }
    const params = { page: page.value, pageSize, sort: sort.value === 'hot' ? 'hot' : '' }
    if (active.value) params.categoryId = active.value
    const data = await auth.client().content.articles(params)
    const rows = data.items || []
    items.value = reset ? rows : [...items.value, ...rows]
    total.value = data.total || 0
    hasMore.value = items.value.length < total.value
    if (hasMore.value) page.value += 1
  } catch (error) {
    uni.showToast({ title: error.message, icon: 'none' })
  } finally {
    loading.value = false
  }
}

async function init() {
  if (mode.value === 'article') {
    try {
      const categories = await auth.client().content.categories()
      tabs.value = [{ id: '', name: '全部', slug: '' }, ...(categories || []).map(item => ({ id: item.id, name: item.name, slug: item.slug }))]
      const target = tabs.value.find(item => item.slug === requestedCategory.value)
      if (target) active.value = target.id
    } catch {
      tabs.value = [{ id: '', name: '全部', slug: '' }]
    }
  }
  await load()
}

function selectCategory(id) { active.value = id; load(true) }
function selectSort(value) { sort.value = value; load(true) }
function openArticle(id) { go(`/pages/article/detail?id=${id}`) }
function openAlbum(id) { go(`/pages/album/detail?id=${id}`) }
function search() { go('/pages/search/index') }

onMounted(init)
onReachBottom(() => { if (mode.value === 'article') load(false) })
</script>

<style scoped>
.category-header{padding:30rpx 30rpx 24rpx}.category-header .eyebrow{margin-bottom:6rpx}.title-row{display:flex;align-items:center;justify-content:space-between;gap:24rpx;min-height:68rpx}.title-row .brand{min-width:0;line-height:1.1}.search-button{display:flex;align-items:center;justify-content:center;flex:0 0 68rpx;width:68rpx;height:68rpx;margin:0;padding:0;border:2rpx solid rgba(191,47,43,.16);border-radius:18rpx;background:rgba(255,255,255,.72);color:#a92b2b;line-height:1;box-shadow:0 8rpx 20rpx rgba(146,55,30,.08)}.search-button::after{border:0}.search-button:active{background:#fff0bd;transform:translateY(1rpx)}.filter-bar{display:flex;gap:14rpx;overflow-x:auto;margin:8rpx 0 16rpx}.filter-bar .pill{flex:0 0 auto}.sort-bar{display:flex;width:100%;height:68rpx;margin-bottom:24rpx;padding:6rpx;border:2rpx solid rgba(191,47,43,.12);border-radius:14rpx;background:rgba(255,255,255,.56);box-sizing:border-box}.sort-option{display:flex;align-items:center;justify-content:center;flex:1;color:#9b7164;font-size:23rpx;font-weight:700;border-radius:10rpx}.sort-option.active{color:#fff4d1;background:#b82f2f}.article-card{padding:24rpx;margin-bottom:18rpx;display:flex;justify-content:space-between;gap:20rpx}.article-main{min-width:0}.article-tag{color:#b87a22;font-size:21rpx;font-weight:800;margin-bottom:8rpx}.article-title{font-size:30rpx;line-height:1.35;font-weight:800;color:#5b2524}.article-summary{font-size:23rpx;color:#9b7164;line-height:1.5;margin-top:8rpx;display:-webkit-box;-webkit-line-clamp:2;-webkit-box-orient:vertical;overflow:hidden}.article-meta{display:flex;gap:20rpx;font-size:21rpx;color:#b59685;margin-top:18rpx}.article-price{flex:0 0 120rpx;align-self:center;color:#c38422;font-size:34rpx;font-weight:900;text-align:right}.article-price text{display:block;font-size:21rpx;color:#bd4c3c;margin-top:8rpx}.album-intro{font-size:23rpx;color:#9b7164;margin:8rpx 0 22rpx}.album-card{display:flex;align-items:center;gap:18rpx;padding:22rpx;margin-bottom:18rpx}.album-cover{flex:0 0 92rpx;width:92rpx;height:92rpx;border-radius:18rpx;background:#fff0bd;border:1rpx solid #e2ac43;display:flex;align-items:center;justify-content:center}.album-cover image{width:76rpx;height:76rpx}.album-main{min-width:0;flex:1}.album-title{font-size:29rpx;font-weight:900;color:#5b2524}.album-description{font-size:22rpx;color:#9b7164;line-height:1.45;margin-top:7rpx;display:-webkit-box;-webkit-line-clamp:2;-webkit-box-orient:vertical;overflow:hidden}.album-term{font-size:21rpx;color:#bd7a21;margin-top:10rpx}.album-price{flex:0 0 94rpx;text-align:right;color:#c38422;font-size:32rpx;font-weight:900}.album-price text{display:block;color:#bd2f2b;font-size:21rpx;margin-top:8rpx}.load-state{text-align:center;padding:20rpx 0 8rpx;color:#b59685;font-size:22rpx}
</style>
