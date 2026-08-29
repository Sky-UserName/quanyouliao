import { requestClient } from '#/api/request';

export type AdminResource =
  | 'users' | 'categories' | 'articles' | 'albums' | 'orders' | 'withdrawals'
  | 'promotion-relations' | 'announcements' | 'banners' | 'faqs' | 'customer-service'
  | 'admin-users' | 'roles' | 'permissions' | 'audit-logs';

export function getAdminResource<T = any>(resource: AdminResource) {
  return requestClient.get<T>(`/${resource}`);
}

export function createAdminResource<T = any>(resource: AdminResource, data: any) {
  return requestClient.post<T>(`/${resource}`, data);
}

export function updateAdminResource<T = any>(resource: AdminResource, id: string, data: any) {
  return requestClient.put<T>(`/${resource}/${id}`, data);
}

export function updateWithdrawal(id: string, data: { status: string; note?: string }) {
  return requestClient.put(`/withdrawals/${id}/status`, data);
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
