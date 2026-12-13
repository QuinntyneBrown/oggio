import type { IconName } from './icon/icon';
export interface NavigationItem {
  label: string;
  href: string;
  icon?: IconName;
  current?: boolean;
}
export interface TabItem {
  label: string;
  disabled?: boolean;
  count?: number;
}
