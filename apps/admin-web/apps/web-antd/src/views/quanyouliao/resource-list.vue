<script lang="ts" setup>
import { computed, h, onMounted, ref } from 'vue';
import { Button, Form, Input, InputNumber, Modal, Select, Space, Switch, Table, Tag, message } from 'ant-design-vue';
import { Page } from '@vben/common-ui';
import { useRoute } from 'vue-router';
import { createAdminResource, getAdminResource, updateWithdrawal, type AdminResource } from '#/api/business';

const route = useRoute();
const resource = computed(() => (route.meta.resource || 'users') as AdminResource);
const title = computed(() => String(route.meta.title || '业务管理'));
const rows = ref<any[]>([]); const loading = ref(false); const modalOpen = ref(false); const saving = ref(false); const form = ref<Record<string, any>>({});
const configs: Record<string, { label: string; columns: string[][] }> = {
  users: { label: '用户', columns: [['nickname','昵称'],['referralCode','邀请码'],['isEnabled','状态'],['createdAtUtc','注册时间']] },
  categories: { label: '彩种', columns: [['name','名称'],['slug','标识'],['sortOrder','排序'],['isEnabled','启用']] },
  articles: { label: '文章', columns: [['title','标题'],['authorName','作者'],['price','价格'],['status','状态'],['purchaseCount','购买数']] },
  albums: { label: '专辑', columns: [['name','名称'],['price','价格'],['validityDays','有效期'],['status','状态']] },
  orders: { label: '订单', columns: [['orderNo','订单号'],['totalAmount','金额'],['status','状态'],['paymentMethod','支付方式'],['createdAtUtc','创建时间']] },
  withdrawals: { label: '提现', columns: [['requestNo','申请单'],['amount','金额'],['method','方式'],['status','状态'],['createdAtUtc','申请时间']] },
  'promotion-relations': { label: '推广关系', columns: [['inviterUserId','推广人'],['inviteeUserId','受邀人'],['boundAtUtc','绑定时间']] },
  announcements: { label: '公告', columns: [['title','标题'],['isPublished','发布状态'],['createdAtUtc','创建时间']] },
  banners: { label: '轮播图', columns: [['title','标题'],['imageUrl','图片'],['sortOrder','排序'],['isEnabled','启用']] },
  faqs: { label: 'FAQ', columns: [['question','问题'],['sortOrder','排序'],['isEnabled','启用']] },
  'customer-service': { label: '客服配置', columns: [['weChatId','微信号'],['serviceHours','服务时间']] },
  'admin-users': { label: '管理员', columns: [['username','账号'],['displayName','姓名'],['roleCode','角色'],['isEnabled','启用']] },
  roles: { label: '角色', columns: [['code','编码'],['name','名称']] },
  permissions: { label: '权限', columns: [['code','编码'],['name','名称']] },
  'audit-logs': { label: '审计日志', columns: [['action','动作'],['resourceType','资源'],['detail','详情'],['createdAtUtc','时间']] },
};
const config = computed(() => configs[resource.value] || { label: '业务数据', columns: [] });
const columns = computed(() => config.value.columns.map(([key, label]: string[]) => ({ title: label, dataIndex: key, key, customRender: ({ text }: any) => key === 'isEnabled' || key === 'isPublished' ? h(Tag, { color: text ? 'green' : 'default' }, () => text ? '启用' : '停用') : key === 'status' ? h(Tag, { color: text === 'paid' || text === 'approved' ? 'green' : text === 'pending' ? 'orange' : 'blue' }, () => text) : key.toLowerCase().includes('amount') || key === 'price' ? `¥${Number(text || 0).toFixed(2)}` : text }))); 
const hasCreate = computed(() => ['categories','articles','albums','announcements','banners','faqs'].includes(resource.value));
async function load() { loading.value = true; try { const result: any = await getAdminResource(resource.value); rows.value = Array.isArray(result) ? result : result.items || [result]; } catch (error: any) { message.error(error?.message || '加载失败'); } finally { loading.value = false; } }
function openCreate() { form.value = resource.value === 'categories' ? { name: '', slug: '', sortOrder: 1 } : resource.value === 'announcements' ? { title: '', content: '', isPublished: true } : resource.value === 'faqs' ? { question: '', answer: '', sortOrder: 1 } : resource.value === 'banners' ? { title: '', imageUrl: '', linkUrl: '', sortOrder: 1 } : { name: '', title: '', description: '', price: 0, status: 'published' }; modalOpen.value = true; }
async function save() { saving.value = true; try { await createAdminResource(resource.value, form.value); message.success('保存成功'); modalOpen.value = false; await load(); } catch (error: any) { message.error(error?.message || '保存失败'); } finally { saving.value = false; } }
async function review(record: any, status: string) { try { await updateWithdrawal(record.id, { status }); message.success('状态已更新'); await load(); } catch (error: any) { message.error(error?.message || '操作失败'); } }
onMounted(load);
</script>

<template>
  <Page :title="title" :description="`管理全有料${config.label}数据`">
    <div class="mb-4 flex justify-between"><Space><Button v-if="hasCreate" type="primary" @click="openCreate">新增{{ config.label }}</Button><Button @click="load">刷新</Button></Space><span class="text-gray-500">共 {{ rows.length }} 条</span></div>
    <Table :columns="columns" :data-source="rows" :loading="loading" row-key="id" :scroll="{ x: 980 }" bordered>
      <template #bodyCell="{ column, record }"><template v-if="resource==='withdrawals' && column.key==='status' && record.status==='pending'"><Space><Tag color="orange">待审核</Tag><Button size="small" type="link" @click="review(record, 'approved')">通过</Button><Button size="small" danger type="link" @click="review(record, 'rejected')">驳回</Button></Space></template></template>
    </Table>
    <Modal v-model:open="modalOpen" :title="`新增${config.label}`" :confirm-loading="saving" @ok="save"><Form layout="vertical"><Form.Item v-for="field in Object.keys(form)" :key="field" :label="field"><Switch v-if="typeof form[field] === 'boolean'" v-model:checked="form[field]" /><InputNumber v-else-if="typeof form[field] === 'number'" v-model:value="form[field]" class="w-full" /><Select v-else-if="field==='status'" v-model:value="form[field]" :options="[{label:'已发布',value:'published'},{label:'草稿',value:'draft'}]" /><Input v-else v-model:value="form[field]" /></Form.Item></Form></Modal>
  </Page>
</template>
