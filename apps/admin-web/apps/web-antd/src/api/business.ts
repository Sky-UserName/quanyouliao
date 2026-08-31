import { requestClient } from '#/api/request';

export type AdminResource =
  | 'users' | 'categories' | 'articles' | 'albums' | 'orders' | 'withdrawals'
  | 'promotion-relations' | 'announcements' | 'banners' | 'faqs' | 'customer-service'
  | 'recharge-plans' | 'audit-logs';

export function getAdminResource<T = any>(resource: AdminResource, params?: Record<string, any>) {
  return requestClient.get<T>(`/${resource}`, { params });
}

export function createAdminResource<T = any>(resource: AdminResource, data: any) {
  return requestClient.post<T>(`/${resource}`, data);
}

export function updateAdminResource<T = any>(resource: AdminResource, id: string, data: any) {
  return requestClient.put<T>(`/${resource}/${id}`, data);
}

export function deleteAdminResource(resource: AdminResource, id: string) {
  return requestClient.delete(`/${resource}/${id}`);
}

export function updateWithdrawal(id: string, data: { status: string; note?: string }) {
  return requestClient.put(`/withdrawals/${id}/status`, data);
}

export function updateUserStatus(id: string, enabled: boolean) {
  return requestClient.put(`/users/${id}/status`, { enabled });
}

export function getAdminOrderDetail(orderNo: string) {
  return requestClient.get(`/orders/${orderNo}`);
}

export function getAdminUserDetail(id: string) {
  return requestClient.get(`/users/${id}`);
}

export function updateCustomerService(data: any) {
  return requestClient.put('/customer-service', data);
}

export function uploadContentImage(file: File, onProgress?: (percent: number) => void) {
  return requestClient.upload<{ url: string }>('/uploads/content-image', { file }, {
    onUploadProgress: (event) => {
      if (event.total) onProgress?.(Math.round((event.loaded / event.total) * 100));
    },
  });
}

export function getDashboard() {
  return requestClient.get<{
    users: number;
    articles: number;
    paidOrders: number;
    pendingWithdrawals: number;
    revenue: number;
    todayRevenue: number;
  }>('/dashboard');
}

export function getFinance(params: { from?: string; to?: string } = {}) {
  const query = new URLSearchParams(Object.entries(params).filter(([, value]) => value) as string[][]).toString();
  return requestClient.get(`/finance${query ? `?${query}` : ''}`);
}

export function getCommissionSetting() {
  return requestClient.get('/settings/commission');
}

export interface ChannelConfigurationItem {
  hasValue: boolean;
  isRequired: boolean;
  isSecret: boolean;
  key: string;
  label: string;
  maskedValue: string;
  value: string;
}

export interface ChannelConfiguration {
  code: string;
  description: string;
  isEnabled: boolean;
  items: ChannelConfigurationItem[];
  name: string;
  updatedAtUtc: string;
}

export function getChannelConfigurations() {
  return requestClient.get<ChannelConfiguration[]>('/channel-configurations');
}

export function saveChannelConfiguration(
  code: string,
  values: Record<string, string>,
) {
  return requestClient.put(`/channel-configurations/${code}`, { values });
}

export function updateChannelConfigurationStatus(
  code: string,
  enabled: boolean,
) {
  return requestClient.put(`/channel-configurations/${code}/status`, {
    enabled,
  });
}
