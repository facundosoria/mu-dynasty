import { Component, inject } from '@angular/core';
import { TestBed } from '@angular/core/testing';
import { Router, provideRouter } from '@angular/router';
import { RouterTestingHarness } from '@angular/router/testing';
import { CLASS_FILTERS, RankingQuery } from './ranking-query';
import { settle } from './ranking.testing';

@Component({ selector: 'mu-probe', template: '', providers: [RankingQuery] })
class Probe {
  readonly query = inject(RankingQuery);
}

async function open(url: string) {
  TestBed.configureTestingModule({
    providers: [provideRouter([{ path: 'ranking', component: Probe }])],
  });
  const harness = await RouterTestingHarness.create();
  const { query } = await harness.navigateByUrl(url, Probe);
  const location = () => TestBed.inject(Router).url;
  return { query, location };
}

describe('RankingQuery', () => {
  it('starts on the characters, without filters, on the first page', async () => {
    const { query } = await open('/ranking');

    expect([
      query.view(),
      query.family(),
      query.onlineOnly(),
      query.pkList(),
      query.page(),
    ]).toEqual(['personajes', 'todas', false, 'asesinos', 1]);
  });

  it('reads its whole state from the URL, and drops what it does not know', async () => {
    const { query } = await open('/ranking?vista=pk&clase=elf&online=true&tipo=heroes&pagina=3');
    expect([
      query.view(),
      query.family(),
      query.onlineOnly(),
      query.pkList(),
      query.page(),
    ]).toEqual(['pk', 'elf', true, 'heroes', 3]);

    await TestBed.inject(Router).navigateByUrl('/ranking?vista=nada&clase=orco&pagina=0');
    await settle();

    expect([query.view(), query.family(), query.page()]).toEqual(['personajes', 'todas', 1]);
  });

  it('offers all the classes and the seven families', () => {
    expect(CLASS_FILTERS).toEqual(['todas', 'dw', 'dk', 'elf', 'mg', 'dl', 'sum', 'rf']);
  });

  it.each([
    [
      'the tab',
      (query: RankingQuery) => {
        query.showView('guilds');
      },
      '/ranking?vista=guilds',
    ],
    [
      'the class',
      (query: RankingQuery) => {
        query.filterByFamily('dk');
      },
      '/ranking?clase=dk',
    ],
    [
      'the online filter',
      (query: RankingQuery) => {
        query.filterByOnline(true);
      },
      '/ranking?online=true',
    ],
    [
      'the PK list',
      (query: RankingQuery) => {
        query.showPkList('heroes');
      },
      '/ranking?tipo=heroes',
    ],
  ])('goes back to the first page when %s changes', async (_, change, expected) => {
    const { query, location } = await open('/ranking?pagina=4');

    change(query);
    expect(query.page()).toBe(1);
    await settle();

    expect(location()).toBe(expected);
  });

  it('keeps the page when what is chosen was already chosen', async () => {
    const { query, location } = await open('/ranking?clase=dk&pagina=4');

    query.filterByFamily('dk');
    query.filterByOnline(false);
    query.showView('personajes');
    await settle();

    expect(query.page()).toBe(4);
    expect(location()).toBe('/ranking?clase=dk&pagina=4');
  });

  it('shows the first tab for one it does not know', async () => {
    const { query } = await open('/ranking?vista=pk');

    query.showView('otra');

    expect(query.view()).toBe('personajes');
  });

  it('clears the filters', async () => {
    const { query, location } = await open('/ranking?clase=dk&online=true&pagina=2');

    query.clearFilters();
    await settle();

    expect(location()).toBe('/ranking');
  });

  it('goes to the page of a place, without the online filter', async () => {
    const { query, location } = await open('/ranking?clase=dk&online=true');

    query.showPlace(57);
    await settle();

    expect(location()).toBe('/ranking?clase=dk&pagina=2');
    query.showPlace(50);
    await settle();
    expect(location()).toBe('/ranking?clase=dk');
    query.goToPage(5);
    await settle();
    expect(location()).toBe('/ranking?clase=dk&pagina=5');
  });
});
