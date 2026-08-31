<script setup lang="ts">
import { onMounted, reactive, ref } from 'vue';
import { Button, Form, InputNumber, Modal, Space, Switch, Table, Tag, message } from 'ant-design-vue';
import { Page } from '@vben/common-ui';
import { createAdminResource, deleteAdminResource, getAdminResource, updateAdminResource } from '#/api/business';

const rows = ref<any[]>([]); const loading = ref(false); const open = ref(false); const saving = ref(false); const editing = ref<any>(null);
const form = reactive({ amount: 0, sortOrder: 1, isEnabled: true });
const columns = [{ title: '充值金额', dataIndex: 'amount', key: 'amount' }, { title: '排序', dataIndex: 'sortOrder', key: 'sortOrder' }, { title: '状态', dataIndex: 'isEnabled', key: 'isEnabled' }, { title: '操作', key: 'actions' }];
async function load() { loading.value = true; try { const data: any = await getAdminResource('recharge-plans'); rows.value = Array.isArray(data) ? data : []; } catch (error: any) { message.error(error?.message || '加载失败'); } finally { loading.value = false; } }
function edit(item?: any) { editing.value = item || null; Object.assign(form, { amount: item?.amount || 0, sortOrder: item?.sortOrder || rows.value.length + 1, isEnabled: item?.isEnabled ?? true }); open.value = true; }
async function save() { if (form.amount <= 0) return message.warning('充值金额必须大于 0'); saving.value = true; try { if (editing.value) await updateAdminResource('recharge-plans', editing.value.id, { ...form }); else await createAdminResource('recharge-plans', { ...form }); message.success('保存成功'); open.value = false; await load(); } catch (error: any) { message.error(error?.message || '保存失败'); } finally { saving.value = false; } }
async function remove(item: any) { Modal.confirm({ title: '删除充值档位', content: `确定删除 ¥${item.amount} 吗？`, onOk: async () => { await deleteAdminResource('recharge-plans', item.id); await load(); message.success('已删除'); } }); }
onMounted(load);
</script>
<template>
  <Page title="充值档位" description="维护用户充值时展示的金额选项">
    <div class="mb-4 flex justify-between"><Button type="primary" @click="edit()">新增档位</Button><Button @click="load">刷新</Button></div>
    <Table :columns="columns" :data-source="rows" :loading="loading" row-key="id" bordered>
      <template #bodyCell="{ column, record }"><template v-if="column.key === 'amount'">¥{{ Number(record.amount).toFixed(2) }}</template><template v-else-if="column.key === 'isEnabled'"><Tag :color="record.isEnabled ? 'green' : 'default'">{{ record.isEnabled ? '启用' : '停用' }}</Tag></template><template v-else-if="column.key === 'actions'"><Space><Button size="small" @click="edit(record)">编辑</Button><Button size="small" danger @click="remove(record)">删除</Button></Space></template></template>
    </Table>
    <Modal v-model:open="open" :title="editing ? '编辑充值档位' : '新增充值档位'" :confirm-loading="saving" @ok="save"><Form layout="vertical"><Form.Item label="金额"><InputNumber v-model:value="form.amount" :min="0.01" :precision="2" class="w-full" /></Form.Item><Form.Item label="排序"><InputNumber v-model:value="form.sortOrder" :min="1" class="w-full" /></Form.Item><Form.Item label="启用"><Switch v-model:checked="form.isEnabled" /></Form.Item></Form></Modal>
  </Page>
</template>
