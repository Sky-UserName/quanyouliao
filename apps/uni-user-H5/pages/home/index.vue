<template>
  <view class="app-page home-page">
    <view class="home-header safe-top">
      <view class="eyebrow">好运市集 · 每日精选</view>
      <view class="title-row">
        <view class="brand">全有料</view>
        <button class="search-button" aria-label="搜索文章" @click="openSearch">
          <Search :size="24" />
        </button>
      </view>
    </view>
    <view class="container">
      <swiper v-if="operations.banners?.length" class="hero card" circular autoplay indicator-dots>
        <swiper-item v-for="banner in operations.banners" :key="banner.id" @click="openBanner(banner.linkUrl)">
          <image :src="banner.imageUrl" mode="aspectFill" />
          <view class="banner-caption">{{ banner.title }}</view>
        </swiper-item>
      </swiper>
      <view v-else class="hero card"><image src="/static/fortune/backgrounds/home-hero.webp" mode="aspectFill" /><view class="hero-overlay"><view class="hero-title">今日好运<br /><text>尽在全有料</text></view><view class="hero-sub">福彩3D · 快乐8 · 平台精选</view></view></view>
      <view v-if="operations.announcements?.length" class="announcement card">
        <view class="announcement-label">公告</view>
        <swiper class="announcement-swiper" vertical circular autoplay>
          <swiper-item v-for="item in operations.announcements" :key="item.id"><text>{{ item.title }}</text></swiper-item>
        </swiper>
      </view>
      <view class="quick-row"><view v-for="item in quickItems" :key="item.label" class="quick-item" @click="item.action"><image class="quick-icon" :src="item.icon" mode="aspectFit" /><text>{{ item.label }}</text></view></view>
      <view class="section-head"><view class="section-title">热门预测</view><text class="muted" @click="openCategory">查看全部 ›</text></view>
      <scroll-view scroll-x class="tabs"><view v-for="tab in tabs" :key="tab.id" class="pill" :class="{ active: activeCategory === tab.id }" @click="activeCategory = tab.id; loadArticles()">{{ tab.name }}</view></scroll-view>
      <view class="article-list"><view v-for="article in articles" :key="article.id" class="article-card card" @click="openArticle(article.id)"><view class="article-main"><view class="article-tag">{{ article.isHot ? '热门' : '预测' }}</view><view class="article-title">{{ article.title }}</view><view class="article-summary">{{ article.summary }}</view><view class="article-meta"><text>全有料平台</text><text>{{ article.viewCount }} 阅读</text></view></view><view class="article-price">¥{{ Number(article.price).toFixed(0) }}<text>解锁</text></view></view></view>
      <view v-if="!loading && !articles.length" class="empty">暂时没有匹配内容</view><view v-if="loading" class="empty">正在加载精选内容...</view>
    </view>
    <BottomNav active="home" />
  </view>
</template>

<script setup>
import { ref, onMounted } from 'vue'
import { Search } from 'lucide-vue-next'
import BottomNav from '../../components/BottomNav.vue'
import { useAuthStore } from '../../stores/auth'
import { go } from '../../utils/format'
const auth = useAuthStore(); const articles = ref([]); const tabs = ref([{ id: '', name: '全部' }]); const activeCategory = ref(''); const loading = ref(false); const operations = ref({ banners: [], announcements: [] })
const quickItems = [{ icon: '/static/fortune/icons/category-active.webp', label: '福彩3D', action: () => go('/pages/content/index?category=fc3d') }, { icon: '/static/fortune/icons/coin.webp', label: '快乐8', action: () => go('/pages/content/index?category=kl8') }, { icon: '/static/fortune/icons/lucky-bag.webp', label: '专辑包月', action: () => go('/pages/content/index?type=album') }]
async function loadArticles() { loading.value = true; try { const params = { page: 1, pageSize: 10, sort: 'hot' }; if (activeCategory.value) params.categoryId = activeCategory.value; const data = await auth.client().content.articles(params); articles.value = data.items || [] } catch (error) { uni.showToast({ title: error.message, icon: 'none' }) } finally { loading.value = false } }
async function loadCategories() { try { const data = await auth.client().content.categories(); tabs.value = [{ id: '', name: '全部' }, ...(data || []).map(x => ({ id: x.id, name: x.name }))] } catch { /* API unavailable until server starts */ } }
async function loadOperations() { try { operations.value = await auth.client().operations.home() } catch { operations.value = { banners: [], announcements: [] } } }
function openArticle(id) { go(`/pages/article/detail?id=${id}`) }; function openSearch() { go('/pages/search/index') }; function openCategory() { go('/pages/content/index') }
function openBanner(url) { if (!url) return; if (url.startsWith('/pages/')) go(url); else if (/^https?:\/\//.test(url)) location.href = url }
onMounted(async () => { if (!auth.hydrated) auth.hydrate(); if (!auth.isLoggedIn) { uni.reLaunch({ url: '/pages/auth/login' }); return } await Promise.all([loadCategories(), loadArticles(), loadOperations()]) })
</script>

<style scoped>
.home-page { position: relative; }
.home-header { padding: 30rpx 30rpx 24rpx; }
.home-header .eyebrow { margin-bottom: 6rpx; }
.title-row { display: flex; align-items: center; justify-content: space-between; gap: 24rpx; min-height: 68rpx; }
.title-row .brand { min-width: 0; line-height: 1.1; }
.search-button { display: flex; align-items: center; justify-content: center; flex: 0 0 68rpx; width: 68rpx; height: 68rpx; margin: 0; padding: 0; border: 2rpx solid rgba(191,47,43,.16); border-radius: 18rpx; background: rgba(255,255,255,.72); color: #a92b2b; line-height: 1; box-shadow: 0 8rpx 20rpx rgba(146,55,30,.08); }
.search-button::after { border: 0; }
.search-button:active { background: #fff0bd; transform: translateY(1rpx); }
.hero { position: relative; overflow: hidden; height: 292rpx; margin-bottom: 24rpx; }
.hero image { width: 100%; height: 100%; }
.hero swiper-item { position: relative; }
.banner-caption { position: absolute; right: 0; bottom: 0; left: 0; padding: 22rpx 26rpx; color: #fff8dd; font-size: 28rpx; font-weight: 800; background: linear-gradient(0deg, rgba(82, 24, 24, .82), transparent); }
.hero-overlay { position: absolute; inset: 0; padding: 42rpx 34rpx; background: linear-gradient(90deg, rgba(117,20,24,.78), rgba(117,20,24,.08)); color: #fff8dd; }
.hero-title { font-size: 46rpx; font-weight: 900; line-height: 1.25; }
.hero-title text { color: #ffd66e; }
.hero-sub { margin-top: 22rpx; font-size: 23rpx; color: #ffeab3; }
.announcement { display: flex; align-items: center; gap: 18rpx; height: 74rpx; margin: -4rpx 0 24rpx; padding: 0 22rpx; overflow: hidden; }
.announcement-label { flex: 0 0 auto; color: #b72e2e; font-size: 22rpx; font-weight: 900; }
.announcement-swiper { flex: 1; min-width: 0; height: 74rpx; color: #74514a; font-size: 23rpx; line-height: 74rpx; }
.announcement-swiper text { display: block; overflow: hidden; white-space: nowrap; text-overflow: ellipsis; }
.quick-row { display: flex; justify-content: space-between; margin-bottom: 38rpx; }
.quick-item { width: 31%; text-align: center; color: #743b32; font-size: 23rpx; }
.quick-icon { display: block; margin: 0 auto 8rpx; width: 82rpx; height: 82rpx; padding: 8rpx; border-radius: 24rpx; background: linear-gradient(145deg, #fff3bd, #f6d271); border: 2rpx solid #e0a530; box-shadow: 0 8rpx 16rpx rgba(175,99,20,.12); }
.section-head { display: flex; justify-content: space-between; align-items: baseline; margin-bottom: 18rpx; }
.tabs { white-space: nowrap; margin: 0 -30rpx 24rpx; padding: 0 30rpx; }
.tabs .pill { margin-right: 14rpx; }
.article-card { padding: 24rpx; margin-bottom: 18rpx; display: flex; justify-content: space-between; gap: 20rpx; }
.article-main { min-width: 0; }
.article-tag { color: #b87a22; font-size: 21rpx; font-weight: 800; margin-bottom: 8rpx; }
.article-title { font-size: 30rpx; line-height: 1.35; font-weight: 800; color: #5b2524; }
.article-summary { font-size: 23rpx; color: #9b7164; line-height: 1.5; margin-top: 8rpx; display: -webkit-box; -webkit-line-clamp: 2; -webkit-box-orient: vertical; overflow: hidden; }
.article-meta { display: flex; gap: 20rpx; font-size: 21rpx; color: #b59685; margin-top: 18rpx; }
.article-price { flex: 0 0 100rpx; align-self: center; color: #c38422; font-size: 34rpx; font-weight: 900; text-align: right; }
.article-price text { display: block; font-size: 21rpx; color: #bd4c3c; margin-top: 8rpx; }
</style>
