<script lang="ts" setup>
import { computed, onMounted, reactive, ref } from 'vue';
import { Button, Form, Input, InputNumber, Modal, Select, Space, Switch, Table, Tag, message } from 'ant-design-vue';
import { Page } from '@vben/common-ui';
import { type ImageUploadOptions, VbenTiptap } from '@vben/plugins/tiptap';
import { createAdminResource, deleteAdminResource, getAdminResource, updateAdminResource, uploadContentImage } from '#/api/business';

type Article = Record<string, any>;
const rows = ref<Article[]>([]);
const categories = ref<Article[]>([]);
const loading = ref(false);
const saving = ref(false);
const modalOpen = ref(false);
const editingId = ref<string | null>(null);
const form = reactive<Article>({
  categoryId: '', title: '', slug: '', summary: '', previewHtml: '', contentHtml: '',
  purchaseGuide: '', purchaseNotice: '', price: 0, status: 'draft', isHot: false,
});

const columns = [
  { title: '标题', dataIndex: 'title', key: 'title', width: 300 },
  { title: '价格', dataIndex: 'price', key: 'price', width: 110 },
  { title: '状态', dataIndex: 'status', key: 'status', width: 110 },
  { title: '热门', dataIndex: 'isHot', key: 'isHot', width: 90 },
  { title: '购买数', dataIndex: 'purchaseCount', key: 'purchaseCount', width: 100 },
  { title: '更新时间', dataIndex: 'updatedAtUtc', key: 'updatedAtUtc', width: 150 },
  { title: '操作', key: 'actions', fixed: 'right' as const, width: 150 },
];
const categoryOptions = computed(() => categories.value.map(item => ({ label: item.name, value: item.id })));
const imageUpload: ImageUploadOptions = {
  accept: 'image/jpeg,image/png,image/gif,image/webp',
  maxSize: 8 * 1024 * 1024,
  upload: async (file, onProgress) => (await uploadContentImage(file, onProgress)).url,
  onUploadError: (error: any) => message.error(error?.message || '图片上传失败'),
};

function resetForm() {
  Object.assign(form, { categoryId: categories.value[0]?.id || '', title: '', slug: '', summary: '', previewHtml: '<p></p>', contentHtml: '<p></p>', purchaseGuide: '<p>购买后即可查看完整内容，已购内容可在个人中心重复阅读。</p>', purchaseNotice: '<p>本内容仅供理性参考，不构成任何保证，请确认后再继续支付。</p>', price: 0, status: 'draft', isHot: false });
}
function openCreate() { editingId.value = null; resetForm(); modalOpen.value = true; }
function openEdit(record: Article) { editingId.value = record.id; Object.assign(form, { ...record, purchaseGuide: record.purchaseGuide || '', purchaseNotice: record.purchaseNotice || '' }); modalOpen.value = true; }
async function load() {
  loading.value = true;
  try {
    const [articleResult, categoryResult] = await Promise.all([getAdminResource('articles'), getAdminResource('categories')]);
    rows.value = Array.isArray(articleResult) ? articleResult : [];
    categories.value = Array.isArray(categoryResult) ? categoryResult : [];
  } catch (error: any) { message.error(error?.message || '加载失败'); } finally { loading.value = false; }
}
async function save() {
  if (!form.categoryId || !form.title.trim() || !form.slug.trim()) { message.warning('请填写分类、标题和标识'); return; }
  saving.value = true;
  try {
    if (editingId.value) await updateAdminResource('articles', editingId.value, { ...form });
    else await createAdminResource('articles', { ...form });
    message.success(editingId.value ? '文章已更新' : '文章已创建'); modalOpen.value = false; await load();
  } catch (error: any) { message.error(error?.message || '保存失败'); } finally { saving.value = false; }
}
function remove(record: Article) { Modal.confirm({ title: '删除文章', content: `确定删除“${record.title}”吗？已有订单的文章不能删除。`, onOk: async () => { try { await deleteAdminResource('articles', record.id); message.success('文章已删除'); await load(); } catch (error: any) { message.error(error?.message || '删除失败'); } } }); }
function formatDate(value: string) { return value ? new Date(value).toLocaleDateString('zh-CN') : '-'; }
onMounted(load);
</script>

<template>
  <Page title="文章管理" description="维护平台文章、购买指南和支付前须知">
    <div class="mb-4 flex justify-between"><Space><Button type="primary" @click="openCreate">新增文章</Button><Button @click="load">刷新</Button></Space><span class="text-gray-500">共 {{ rows.length }} 篇</span></div>
    <Table :columns="columns" :data-source="rows" :loading="loading" row-key="id" :scroll="{ x: 980 }" bordered>
      <template #bodyCell="{ column, record }">
        <template v-if="column.key === 'price'">¥{{ Number(record.price || 0).toFixed(2) }}</template>
        <template v-else-if="column.key === 'status'"><Tag :color="record.status === 'published' ? 'green' : 'default'">{{ record.status === 'published' ? '已发布' : '草稿' }}</Tag></template>
        <template v-else-if="column.key === 'isHot'"><Tag :color="record.isHot ? 'orange' : 'default'">{{ record.isHot ? '热门' : '普通' }}</Tag></template>
        <template v-else-if="column.key === 'updatedAtUtc'">{{ formatDate(record.updatedAtUtc) }}</template>
        <template v-else-if="column.key === 'title'"><a @click="openEdit(record)">{{ record.title }}</a></template>
        <template v-else-if="column.key === 'actions'"><Space><Button size="small" type="link" @click="openEdit(record)">编辑</Button><Button size="small" type="link" danger @click="remove(record)">删除</Button></Space></template>
      </template>
    </Table>
    <Modal v-model:open="modalOpen" :title="editingId ? '编辑文章' : '新增文章'" width="960px" :confirm-loading="saving" @ok="save">
      <Form layout="vertical" class="article-form">
        <div class="grid grid-cols-2 gap-4"><Form.Item label="所属彩种" required><Select v-model:value="form.categoryId" :options="categoryOptions" placeholder="选择彩种" /></Form.Item><Form.Item label="文章标识" required><Input v-model:value="form.slug" placeholder="例如 fc3d-20260829" /></Form.Item></div>
        <Form.Item label="文章标题" required><Input v-model:value="form.title" /></Form.Item>
        <Form.Item label="摘要"><Input.TextArea v-model:value="form.summary" :rows="2" /></Form.Item>
        <div class="grid grid-cols-2 gap-4"><Form.Item label="价格"><InputNumber v-model:value="form.price" :min="0" :precision="2" class="w-full" /></Form.Item><Form.Item label="发布状态"><Select v-model:value="form.status" :options="[{label:'已发布',value:'published'},{label:'草稿',value:'draft'}]" /></Form.Item></div>
        <Form.Item label="热门文章"><Switch v-model:checked="form.isHot" /></Form.Item>
        <Form.Item label="预览内容"><VbenTiptap v-model="form.previewHtml" :image-upload="imageUpload" :min-height="160" :max-height="300" placeholder="未购买用户可见的预览内容" /></Form.Item>
        <Form.Item label="完整内容"><VbenTiptap v-model="form.contentHtml" :image-upload="imageUpload" :min-height="260" :max-height="520" placeholder="购买后展示的完整内容" /></Form.Item>
        <Form.Item label="用户购买指南"><VbenTiptap v-model="form.purchaseGuide" :image-upload="imageUpload" :min-height="140" :max-height="260" placeholder="显示在文章内容下方" /></Form.Item>
        <Form.Item label="用户购买须知"><VbenTiptap v-model="form.purchaseNotice" :min-height="140" :max-height="260" placeholder="用户点击解锁时先看到" /></Form.Item>
      </Form>
    </Modal>
  </Page>
</template>
