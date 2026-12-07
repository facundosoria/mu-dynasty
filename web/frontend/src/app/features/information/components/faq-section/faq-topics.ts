import type { FaqItem, FaqTopic } from '@data-access/models';

const TOPICS: Record<FaqTopic, string> = {
  general: $localize`General`,
  descargas: $localize`Descargas`,
  cuentas: $localize`Cuentas`,
  soporte: $localize`Soporte`,
};

export interface FaqGroup {
  readonly topic: FaqTopic;
  readonly title: string;
  readonly items: readonly FaqItem[];
}

/** The questions by topic, in the order of the topics; a topic without questions is left out. */
export function groupByTopic(items: readonly FaqItem[]): readonly FaqGroup[] {
  return (Object.keys(TOPICS) as FaqTopic[])
    .map((topic) => ({
      topic,
      title: TOPICS[topic],
      items: items.filter((item) => item.topic === topic),
    }))
    .filter((group) => group.items.length > 0);
}
