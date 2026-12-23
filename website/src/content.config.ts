import { defineCollection } from 'astro:content';
import { glob } from 'astro/loaders';
import { z } from 'astro/zod';
import { docsLoader } from '@astrojs/starlight/loaders';
import { docsSchema } from '@astrojs/starlight/schema';

export const collections = {
  library: defineCollection({
    loader: glob({ base: './src/generated/library', pattern: '**/*.md' }),
    schema: z.object({ source: z.string(), route: z.string(), title: z.string(), description: z.string().optional() }),
  }),
  docs: defineCollection({
    loader: docsLoader(),
    schema: docsSchema({ extend: z.object({ source: z.string().optional(), device: z.string().optional() }) }),
  }),
};
