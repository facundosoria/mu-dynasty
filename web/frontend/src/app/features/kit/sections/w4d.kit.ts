import { Component } from '@angular/core';
import type { FaqItem, GameEvent } from '@data-access/models';
import { FaqList, FaqListSkeleton } from '@widgets/content';
import { EventCountdown } from '@widgets/events';

/** A fixed instant, so the specimens never change. */
const NOW = Date.parse('2027-01-20T02:00:00Z');

const event: GameEvent = {
  id: 'blood-castle',
  name: 'Blood Castle',
  kind: 'mini-game',
  description: 'Entrá con tu Cloak of Invisibility y rescatá el arma del arcángel.',
  nextStartsAt: '2027-01-20T02:12:30Z',
  durationMinutes: 20,
  timesOfDay: ['01:00', '05:00'],
};

const STATES: readonly GameEvent[] = [
  { ...event, id: 'unscheduled', nextStartsAt: null },
  { ...event, id: 'upcoming' },
  { ...event, id: 'running', nextStartsAt: '2027-01-20T01:55:00Z' },
];

const QUESTIONS: readonly FaqItem[] = [
  {
    id: 'es-gratis',
    topic: 'general',
    question: '¿Es gratis?',
    answerHtml: '<p>Sí. Jugar es gratis.</p>',
    featured: true,
  },
  {
    id: 'hay-resets',
    topic: 'general',
    question: '¿Hay resets?',
    answerHtml: '<p>No. El progreso es por nivel y nivel master.</p>',
    featured: true,
  },
];

/** The widgets of events and frequent questions. */
@Component({
  selector: 'mu-w4d-kit',
  imports: [EventCountdown, FaqList, FaqListSkeleton],
  host: { class: 'mu-stack' },
  template: `<h3 i18n>Cuenta regresiva de un evento</h3>
    @for (state of states; track state.id) {
      <mu-event-countdown [event]="state" [now]="now" />
    }
    <mu-event-countdown [event]="card" [now]="now" variant="card" />
    <h3 i18n>Preguntas frecuentes</h3>
    <mu-faq-list [items]="questions" [group]="faqGroup" [headingLevel]="4" />
    <mu-faq-list-skeleton [count]="2" />`,
})
export class W4dKit {
  protected readonly faqGroup = 'kit-faq';
  protected readonly now = NOW;
  protected readonly states = STATES;
  protected readonly card = event;
  protected readonly questions = QUESTIONS;
}
