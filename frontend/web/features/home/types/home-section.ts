import type { LucideIcon } from "lucide-react";

/** An item shown with an icon; its text is looked up in translations by key. */
export type IconListItem<TKey extends string = string> = {
  key: TKey;
  icon: LucideIcon;
};
