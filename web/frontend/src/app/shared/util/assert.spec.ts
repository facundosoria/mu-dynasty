import { assertNever } from './assert';

describe('assertNever', () => {
  it('names the value that should not exist', () => {
    expect(() => assertNever('surprise' as never)).toThrow('Unexpected value: "surprise"');
  });
});
