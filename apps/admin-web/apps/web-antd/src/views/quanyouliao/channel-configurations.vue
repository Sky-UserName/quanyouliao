<script lang="ts" setup>
import type { ChannelConfiguration } from '#/api/business';

import { onMounted, reactive, ref } from 'vue';

import { Page } from '@vben/common-ui';
import {
  Button,
  Card,
  Col,
  Form,
  Input,
  InputPassword,
  Row,
  Space,
  Tag,
  message,
} from 'ant-design-vue';

import {
  getChannelConfigurations,
  saveChannelConfiguration,
  updateChannelConfigurationStatus,
} from '#/api/business';

const configurations = ref<ChannelConfiguration[]>([]);
const drafts = reactive<Record<string, Record<string, string>>>({});
const loading = ref(true);
const savingCode = ref('');
const statusCode = ref('');

function applyDrafts(rows: ChannelConfiguration[]) {
  for (const configuration of rows) {
    drafts[configuration.code] = Object.fromEntries(
      configuration.items.map((item) => [item.key, item.isSecret ? '' : item.value]),
    );
  }
}

async function load() {
  loading.value = true;
  try {
    const rows = await getChannelConfigurations();
    configurations.value = rows;
    applyDrafts(rows);
  } finally {
    loading.value = false;
  }
}

async function save(configuration: ChannelConfiguration) {
  savingCode.value = configuration.code;
  try {
    await saveChannelConfiguration(
      configuration.code,
      drafts[configuration.code] ?? {},
    );
    message.success(`${configuration.name}已保存`);
    await load();
  } finally {
    savingCode.value = '';
  }
}

async function toggle(configuration: ChannelConfiguration) {
  statusCode.value = configuration.code;
  try {
    await updateChannelConfigurationStatus(
      configuration.code,
      !configuration.isEnabled,
    );
    message.success(configuration.isEnabled ? '已停用' : '已启用');
    await load();
  } finally {
    statusCode.value = '';
  }
}

onMounted(load);
</script>

<template>
  <Page title="渠道配置">
    <div class="configuration-list">
      <Card
        v-for="configuration in configurations"
        :key="configuration.code"
        :loading="loading"
        size="small"
      >
        <template #title>
          <Space>
            <span>{{ configuration.name }}</span>
            <Tag :color="configuration.isEnabled ? 'green' : 'default'">
              {{ configuration.isEnabled ? '已启用' : '未启用' }}
            </Tag>
          </Space>
        </template>
        <template #extra>
          <Space>
            <Button
              :loading="savingCode === configuration.code"
              @click="save(configuration)"
            >
              保存配置
            </Button>
            <Button
              :danger="configuration.isEnabled"
              :loading="statusCode === configuration.code"
              :type="configuration.isEnabled ? 'default' : 'primary'"
              @click="toggle(configuration)"
            >
              {{ configuration.isEnabled ? '停用' : '启用' }}
            </Button>
          </Space>
        </template>

        <Form layout="vertical">
          <Row :gutter="16">
            <Col
              v-for="item in configuration.items"
              :key="item.key"
              :lg="12"
              :md="12"
              :sm="24"
              :xs="24"
            >
              <Form.Item :required="item.isRequired">
                <template #label>
                  <Space size="small">
                    <span>{{ item.label }}</span>
                    <Tag v-if="item.isSecret && item.hasValue" color="blue">
                      已保存
                    </Tag>
                  </Space>
                </template>
                <InputPassword
                  v-if="item.isSecret"
                  v-model:value="drafts[configuration.code]![item.key]"
                  :placeholder="item.hasValue ? '留空则不修改' : '请输入密钥'"
                  autocomplete="new-password"
                />
                <Input
                  v-else
                  v-model:value="drafts[configuration.code]![item.key]"
                  :placeholder="`请输入${item.label}`"
                />
              </Form.Item>
            </Col>
          </Row>
        </Form>
      </Card>
    </div>
  </Page>
</template>

<style scoped>
.configuration-list {
  display: grid;
  gap: 16px;
}
</style>
