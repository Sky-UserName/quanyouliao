<template>
  <view class="bottom-nav">
    <view class="bottom-nav-inner">
      <view
        v-for="item in items"
        :key="item.key"
        class="bottom-nav-item"
        :class="{ active: active === item.key }"
        @click="navigate(item.path)"
      >
        <view class="bottom-nav-icon">
          <image :src="active === item.key ? item.activeIcon : item.icon" mode="aspectFit" />
        </view>
        <text>{{ item.label }}</text>
      </view>
    </view>
  </view>
</template>

<script setup>
defineProps({
  active: {
    type: String,
    default: '',
  },
})

const items = [
  {
    key: 'home',
    label: '首页',
    path: '/pages/home/index',
    icon: '/static/fortune/icons/home.webp',
    activeIcon: '/static/fortune/icons/home-active.webp',
  },
  {
    key: 'content',
    label: '分类',
    path: '/pages/content/index',
    icon: '/static/fortune/icons/category.webp',
    activeIcon: '/static/fortune/icons/category-active.webp',
  },
  {
    key: 'promotion',
    label: '推广',
    path: '/pages/promotion/index',
    icon: '/static/fortune/icons/promotion.webp',
    activeIcon: '/static/fortune/icons/promotion-active.webp',
  },
  {
    key: 'profile',
    label: '我的',
    path: '/pages/profile/index',
    icon: '/static/fortune/icons/profile.webp',
    activeIcon: '/static/fortune/icons/profile-active.webp',
  },
]

function navigate(path) {
  uni.reLaunch({ url: path })
}
</script>

<style scoped>
.bottom-nav {
  position: fixed;
  z-index: 30;
  right: 0;
  bottom: 0;
  left: 0;
  padding: 10rpx 20rpx calc(10rpx + env(safe-area-inset-bottom));
  background:
    linear-gradient(180deg, rgba(171, 37, 39, .96), rgba(111, 22, 31, .98)),
    url('/static/fortune/backgrounds/nav-texture.webp') center / cover;
  box-shadow: 0 -8rpx 28rpx rgba(91, 27, 20, .18);
}

.bottom-nav-inner {
  display: grid;
  grid-template-columns: repeat(4, 1fr);
  max-width: 780px;
  min-height: 112rpx;
  margin: 0 auto;
}

.bottom-nav-item {
  display: flex;
  align-items: center;
  justify-content: center;
  flex-direction: column;
  min-width: 0;
  gap: 2rpx;
  color: #ffecc3;
  font-size: 22rpx;
  font-weight: 700;
  opacity: .92;
}

.bottom-nav-item.active {
  color: #ffd663;
  opacity: 1;
}

.bottom-nav-icon {
  display: flex;
  align-items: center;
  justify-content: center;
  width: 68rpx;
  height: 68rpx;
  border-radius: 22rpx;
  background: rgba(255, 229, 160, .1);
}

.bottom-nav-item.active .bottom-nav-icon {
  background: rgba(255, 217, 104, .2);
  box-shadow: 0 0 0 2rpx rgba(255, 221, 117, .48), 0 5rpx 16rpx rgba(255, 214, 90, .18);
}

.bottom-nav-icon image {
  width: 58rpx;
  height: 58rpx;
}
</style>
