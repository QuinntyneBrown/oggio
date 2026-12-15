import { test as base } from './admin';
import { AdminImagesPage } from '../pages/admin-images';

type Picture = (
  name: string,
  width?: number,
  height?: number,
) => Promise<{ name: string; mimeType: string; buffer: Buffer }>;

export const test = base.extend<{ images: AdminImagesPage; picture: Picture }>({
  images: async ({ page }, use) => use(new AdminImagesPage(page)),
  // Real encoded files exercise the browser decoder, including the dimension limits.
  picture: async ({ page }, use) =>
    use(async (name, width = 1600, height = 900) => {
      const mimeType = name.endsWith('.png') ? 'image/png' : 'image/jpeg';
      const data = await page.evaluate(
        ({ width, height, mimeType }) => {
          const canvas = document.createElement('canvas');
          canvas.width = width;
          canvas.height = height;
          return canvas.toDataURL(mimeType).split(',')[1];
        },
        { width, height, mimeType },
      );
      return { name, mimeType, buffer: Buffer.from(data, 'base64') };
    }),
});
export { expect } from './admin';
