import { Faker, en } from '@faker-js/faker';

const SEED = 20270116;

/** A generator that yields the same sequence on every run. */
export function seededFaker(): Faker {
  const faker = new Faker({ locale: [en] });
  faker.seed(SEED);
  return faker;
}
