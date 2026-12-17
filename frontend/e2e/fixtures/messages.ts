import { expect, type Locator } from '@playwright/test';

/** One line, or a heading with more under it (L2-078 criterion 6). */
const sizes = {
  line: { padding: '12px 16px', gap: '8px', text: '14px', icon: 16 },
  heading: { padding: '16px', gap: '12px', text: '15px', icon: 20 },
};
/** The colour of the box and of everything in it. */
const tones = {
  danger: {
    light: ['rgb(249, 222, 219)', 'rgb(179, 38, 30)'],
    dark: ['rgb(61, 20, 51)', 'rgb(255, 140, 140)'],
  },
  warning: {
    light: ['rgb(238, 227, 255)', 'rgb(101, 25, 201)'],
    dark: ['rgb(42, 29, 94)', 'rgb(232, 207, 255)'],
  },
};
export type Theme = 'light' | 'dark';

/** Hold a message to the design: a soft box without an edge, in one of two sizes and two colours. */
export async function expectMessage(
  message: Locator,
  size: keyof typeof sizes,
  tone: keyof typeof tones,
  theme: Theme,
) {
  const [wash, words] = tones[tone][theme];
  await expect(message).toBeVisible();
  const look = await message.evaluate((box) => {
    const style = getComputedStyle(box);
    const icon = box.querySelector(':scope > og-icon svg');
    const text = document.createTreeWalker(box, NodeFilter.SHOW_TEXT, (node) =>
      node.textContent!.trim() ? NodeFilter.FILTER_ACCEPT : NodeFilter.FILTER_SKIP,
    );
    const first = getComputedStyle(text.nextNode()!.parentElement!);
    return {
      padding: style.padding,
      gap: style.columnGap,
      corners: style.borderRadius,
      edge: style.borderWidth,
      shadow: style.boxShadow,
      wash: style.backgroundColor,
      words: first.color,
      text: first.fontSize,
      icon: icon && [icon.getBoundingClientRect().width, getComputedStyle(icon).color],
    };
  });
  const { icon, ...box } = sizes[size];
  expect(look).toEqual({
    ...box,
    corners: '16px',
    edge: '0px',
    shadow: 'none',
    wash,
    words,
    icon: tone === 'warning' ? null : [icon, words],
  });
}

/** What can be done about one line ends it, without making the box taller than its words. */
export async function expectActionAtTheEnd(message: Locator, name: string) {
  const action = message.getByRole('button', { name });
  const colour = await message.evaluate((box) => getComputedStyle(box).color);
  await expect(action).toHaveCSS('color', colour);
  const box = (await message.boundingBox())!;
  const button = (await action.boundingBox())!;
  const words = (await message.locator('.alert__text').boundingBox())!;
  expect(button.x + button.width, 'the action ends the line').toBeCloseTo(
    box.x + box.width - 16,
    0,
  );
  expect(words.x + words.width).toBeLessThanOrEqual(button.x - 8);
  expect(box.height, 'as tall as its words').toBeCloseTo(words.height + 24, 0);
  expect(button.height, 'a full target').toBeGreaterThanOrEqual(44);
}
