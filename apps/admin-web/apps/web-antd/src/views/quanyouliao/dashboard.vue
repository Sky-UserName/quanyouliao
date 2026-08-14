<script lang="ts" setup>
import { onMounted, ref } from 'vue';
import { Card, Col, Row, Statistic, Tag } from 'ant-design-vue';
import { Page } from '@vben/common-ui';
import { getDashboard } from '#/api/business';

const loading = ref(true);
const metrics = ref({ users: 0, articles: 0, paidOrders: 0, pendingWithdrawals: 0, revenue: 0, todayRevenue: 0 });
async function load() { try { metrics.value = await getDashboard(); } finally { loading.value = false; } }
onMounted(load);
</script>

<template>
  <Page title="运营总览" description="全有料好运市集的关键经营指标">
    <Row :gutter="16" class="mb-4">
      <Col :span="6"><Card><Statistic title="累计用户" :value="metrics.users" :loading="loading" /></Card></Col>
      <Col :span="6"><Card><Statistic title="已发布文章" :value="metrics.articles" :loading="loading" /></Card></Col>
      <Col :span="6"><Card><Statistic title="已支付订单" :value="metrics.paidOrders" :loading="loading" /></Card></Col>
      <Col :span="6"><Card><Statistic title="待审核提现" :value="metrics.pendingWithdrawals" :loading="loading" /></Card></Col>
    </Row>
    <Row :gutter="16">
      <Col :span="12"><Card title="收入概览"><Statistic title="累计支付收入" prefix="¥" :value="metrics.revenue" :precision="2" /><Tag color="green">今日 ¥{{ Number(metrics.todayRevenue).toFixed(2) }}</Tag></Card></Col>
      <Col :span="12"><Card title="运营提示"><p>文章发布后会同步到 H5 内容列表。</p><p>提现审核通过后由运营线下打款，并在后台标记为“已打款”。</p></Card></Col>
    </Row>
  </Page>
</template>
