<script lang="ts" setup>
import { computed, onMounted, reactive, ref } from 'vue';
import { Button, Form, Image, Input, Modal, Select, Space, Table, Tag, message } from 'ant-design-vue';
import { Page } from '@vben/common-ui';
import { getAdminResource, updateWithdrawal } from '#/api/business';

type Withdrawal = Record<string, any>;
const rows = ref<Withdrawal[]>([]); const loading = ref(false); const reviewOpen = ref(false); const saving = ref(false); const selected = ref<Withdrawal | null>(null);
const review = reactive({ status: 'approved', note: '' });
const statusOptions = [{ label: '全部状态', value: '' }, { label: '待审核', value: 'pending' }, { label: '已通过', value: 'approved' }, { label: '已打款', value: 'paid' }, { label: '已驳回', value: 'rejected' }];
const filterStatus = ref('');
const columns = [{ title: '申请单', dataIndex: 'requestNo', key: 'requestNo', width: 220 }, { title: '金额', dataIndex: 'amount', key: 'amount', width: 110 }, { title: '方式', dataIndex: 'method', key: 'method', width: 100 }, { title: '收款人', dataIndex: 'realNameSnapshot', key: 'realNameSnapshot', width: 120 }, { title: '状态', dataIndex: 'status', key: 'status', width: 110 }, { title: '申请时间', dataIndex: 'createdAtUtc', key: 'createdAtUtc', width: 150 }, { title: '操作', key: 'actions', width: 220, fixed: 'right' as const }];
const filteredRows = computed(() => filterStatus.value ? rows.value.filter(item => item.status === filterStatus.value) : rows.value);
function formatDate(value: string) { return value ? new Date(value).toLocaleDateString('zh-CN') : '-'; }
function methodText(value: string) { return value === 'alipay' ? '支付宝' : '微信'; }
function statusText(value: string) { return value === 'approved' ? '已通过' : value === 'paid' ? '已打款' : value === 'rejected' ? '已驳回' : '待审核'; }
async function load() { loading.value = true; try { const result: any = await getAdminResource('withdrawals'); rows.value = Array.isArray(result) ? result : []; } catch (error: any) { message.error(error?.message || '加载失败'); } finally { loading.value = false; } }
function openReview(record: Withdrawal, status = record.status === 'approved' ? 'paid' : 'approved') { selected.value = record; review.status = status; review.note = record.reviewNote || ''; reviewOpen.value = true; }
async function saveReview() { if (!selected.value) return; saving.value = true; try { await updateWithdrawal(selected.value.id, { status: review.status, note: review.note }); message.success('提现状态已更新'); reviewOpen.value = false; await load(); } catch (error: any) { message.error(error?.message || '操作失败'); } finally { saving.value = false; } }
onMounted(load);
</script>

<template>
  <Page title="提现审核" description="审核佣金提现申请并记录打款状态">
    <div class="mb-4 flex justify-between"><Space><Select v-model:value="filterStatus" :options="statusOptions" style="width: 140px" /><Button @click="load">刷新</Button></Space><span class="text-gray-500">共 {{ filteredRows.length }} 条</span></div>
    <Table :columns="columns" :data-source="filteredRows" :loading="loading" row-key="id" :scroll="{ x: 1120 }" bordered>
      <template #bodyCell="{ column, record }">
        <template v-if="column.key === 'amount'">¥{{ Number(record.amount || 0).toFixed(2) }}</template>
        <template v-else-if="column.key === 'method'">{{ methodText(record.method) }}</template>
        <template v-else-if="column.key === 'status'"><Tag :color="record.status === 'pending' ? 'orange' : record.status === 'rejected' ? 'red' : 'green'">{{ statusText(record.status) }}</Tag></template>
        <template v-else-if="column.key === 'createdAtUtc'">{{ formatDate(record.createdAtUtc) }}</template>
        <template v-else-if="column.key === 'actions'"><Space><Button size="small" @click="openReview(record)">查看资料</Button><Button v-if="record.status === 'pending'" size="small" type="primary" @click="openReview(record, 'approved')">通过</Button><Button v-if="record.status === 'pending'" size="small" danger @click="openReview(record, 'rejected')">驳回</Button><Button v-if="record.status === 'approved'" size="small" type="primary" @click="openReview(record, 'paid')">标记已打款</Button></Space></template>
      </template>
    </Table>
    <Modal v-model:open="reviewOpen" title="提现资料与审核" :confirm-loading="saving" @ok="saveReview">
      <template v-if="selected"><div class="detail-grid"><span>申请单</span><b>{{ selected.requestNo }}</b><span>提现方式</span><b>{{ methodText(selected.method) }}</b><span>真实姓名</span><b>{{ selected.realNameSnapshot || '-' }}</b><span>支付宝账号</span><b>{{ selected.accountSnapshot || '-' }}</b><span>申请金额</span><b>¥{{ Number(selected.amount || 0).toFixed(2) }}</b></div><div v-if="selected.qrCodeUrlSnapshot" class="qr-preview"><div class="mb-2 text-gray-500">收款码</div><Image :src="selected.qrCodeUrlSnapshot" :width="180" /></div><Form layout="vertical" class="mt-4"><Form.Item label="审核动作"><Select v-model:value="review.status" :options="selected.status === 'approved' ? [{label:'标记已打款',value:'paid'}] : [{label:'通过',value:'approved'},{label:'驳回',value:'rejected'}]" /></Form.Item><Form.Item label="审核备注"><Input.TextArea v-model:value="review.note" :rows="3" placeholder="驳回时请填写原因，打款时可记录凭证号" /></Form.Item></Form></template>
    </Modal>
  </Page>
</template>
