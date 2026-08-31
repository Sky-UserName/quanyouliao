<script setup lang="ts">
import { onMounted, reactive, ref } from 'vue';
import { Button, Card, DatePicker, Row, Col, Statistic, Table, message } from 'ant-design-vue';
import { Page } from '@vben/common-ui';
import { getFinance } from '#/api/business';

const loading = ref(false); const result = reactive<any>({ orderCount: 0, revenue: 0, recharge: 0, commission: 0, byPaymentMethod: [] }); const range = ref<any>(null);
const columns = [{ title: '支付方式', dataIndex: 'paymentMethod', key: 'paymentMethod' }, { title: '订单数', dataIndex: 'orderCount', key: 'orderCount' }, { title: '金额', dataIndex: 'amount', key: 'amount' }];
function methodText(value: string) { return value === 'wechat' ? '微信' : value === 'alipay' ? '支付宝' : '余额'; }
async function load() { loading.value = true; try { const params: any = {}; if (range.value?.[0]) params.from = range.value[0].toISOString(); if (range.value?.[1]) params.to = range.value[1].endOf('day').toISOString(); Object.assign(result, await getFinance(params)); } catch (error: any) { message.error(error?.message || '加载失败'); } finally { loading.value = false; } }
onMounted(load);
</script>
<template>
  <Page title="财务统计" description="按支付方式查看交易收入、充值和佣金支出">
    <div class="mb-4 flex gap-3"><DatePicker.RangePicker v-model:value="range" /><Button type="primary" @click="load">查询</Button></div>
    <Row :gutter="16" class="mb-4"><Col :span="6"><Card><Statistic title="已支付订单" :value="result.orderCount" /></Card></Col><Col :span="6"><Card><Statistic title="交易总额" prefix="¥" :value="result.revenue" :precision="2" /></Card></Col><Col :span="6"><Card><Statistic title="充值总额" prefix="¥" :value="result.recharge" :precision="2" /></Card></Col><Col :span="6"><Card><Statistic title="佣金支出" prefix="¥" :value="result.commission" :precision="2" /></Card></Col></Row>
    <Card title="支付方式明细"><Table :columns="columns" :data-source="result.byPaymentMethod" :loading="loading" row-key="paymentMethod" bordered><template #bodyCell="{ column, record }"><template v-if="column.key === 'paymentMethod'">{{ methodText(record.paymentMethod) }}</template><template v-else-if="column.key === 'amount'">¥{{ Number(record.amount || 0).toFixed(2) }}</template></template></Table></Card>
  </Page>
</template>
