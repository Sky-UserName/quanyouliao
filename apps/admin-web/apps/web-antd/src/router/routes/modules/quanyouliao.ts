import type { RouteRecordRaw } from 'vue-router';

const page = () => import('#/views/quanyouliao/resource-list.vue');

const routes: RouteRecordRaw[] = [
  {
    name: 'QuanYouLiao',
    path: '/quanyouliao',
    meta: { title: '全有料业务', icon: 'lucide:coins', order: 1 },
    children: [
      { name: 'Users', path: 'users', meta: { title: '用户管理', icon: 'lucide:users', resource: 'users' } as any, component: page },
      { name: 'Categories', path: 'categories', meta: { title: '彩种管理', icon: 'lucide:layers-3', resource: 'categories' } as any, component: page },
      { name: 'Articles', path: 'articles', meta: { title: '文章管理', icon: 'lucide:file-text', resource: 'articles' } as any, component: () => import('#/views/quanyouliao/article-management.vue') },
      { name: 'Albums', path: 'albums', meta: { title: '专辑管理', icon: 'lucide:library', resource: 'albums' } as any, component: page },
      { name: 'Orders', path: 'orders', meta: { title: '订单查询', icon: 'lucide:shopping-bag', resource: 'orders' } as any, component: page },
      { name: 'Recharge', path: 'recharge', meta: { title: '充值档位', icon: 'lucide:wallet-cards' }, component: () => import('#/views/quanyouliao/recharge-plans.vue') },
      { name: 'Promotions', path: 'promotions', meta: { title: '推广关系', icon: 'lucide:share-2', resource: 'promotion-relations' } as any, component: page },
      { name: 'Withdrawals', path: 'withdrawals', meta: { title: '提现审核', icon: 'lucide:banknote-arrow-up', resource: 'withdrawals' } as any, component: () => import('#/views/quanyouliao/withdrawal-management.vue') },
      { name: 'Finance', path: 'finance', meta: { title: '财务统计', icon: 'lucide:chart-no-axes-combined' }, component: () => import('#/views/quanyouliao/finance.vue') },
      { name: 'Announcements', path: 'announcements', meta: { title: '公告管理', icon: 'lucide:megaphone', resource: 'announcements' } as any, component: page },
      { name: 'Banners', path: 'banners', meta: { title: '轮播图管理', icon: 'lucide:images', resource: 'banners' } as any, component: page },
      { name: 'Faqs', path: 'faqs', meta: { title: 'FAQ 管理', icon: 'lucide:circle-help', resource: 'faqs' } as any, component: page },
      { name: 'CustomerService', path: 'customer-service', meta: { title: '客服配置', icon: 'lucide:headset', resource: 'customer-service' } as any, component: page },
      { name: 'ChannelConfigurations', path: 'channel-configurations', meta: { title: '渠道配置', icon: 'lucide:sliders-horizontal' }, component: () => import('#/views/quanyouliao/channel-configurations.vue') },
      { name: 'AuditLogs', path: 'audit-logs', meta: { title: '审计日志', icon: 'lucide:history', resource: 'audit-logs' } as any, component: page },
    ],
  },
];

export default routes;
