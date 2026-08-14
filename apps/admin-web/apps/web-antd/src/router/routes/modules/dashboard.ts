import type { RouteRecordRaw } from 'vue-router';

const routes: RouteRecordRaw[] = [
  {
    meta: {
      icon: 'lucide:layout-dashboard',
      order: -1,
      title: '数据看板',
    },
    name: 'Dashboard',
    path: '/dashboard',
    children: [
      {
        name: 'Overview',
        path: 'overview',
        component: () => import('#/views/quanyouliao/dashboard.vue'),
        meta: {
          affixTab: true,
          icon: 'lucide:area-chart',
          title: '运营总览',
        },
      },
    ],
  },
];

export default routes;
