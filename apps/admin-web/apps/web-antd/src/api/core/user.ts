import type { UserInfo } from '@vben/types';

import { requestClient } from '#/api/request';

/**
 * 获取用户信息
 */
export async function getUserInfoApi() {
  return requestClient.get<UserInfo>('/auth/me');
}

export async function updateAdminProfileApi(data: { displayName: string }) {
  return requestClient.put<UserInfo>('/auth/me', data);
}

export async function changeAdminPasswordApi(data: { oldPassword: string; newPassword: string }) {
  return requestClient.put('/auth/password', data);
}
