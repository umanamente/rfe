import { defineCollection } from 'astro:content';
import { glob } from 'astro/loaders';
import { z } from 'astro/zod';
import { docsLoader } from '@astrojs/starlight/loaders';
import { docsSchema } from '@astrojs/starlight/schema';

export const collections = {
  library: defineCollection({
    loader: glob({ base: './src/generated/library', pattern: '**/*.md' }),
    schema: z.object({ source: z.string(), edit: z.string().optional(), route: z.string(), title: z.string(), description: z.string().optional() }),
  }),
  releases: defineCollection({ loader: glob({ base: './src/generated/releases', pattern: '**/*.md', generateId: ({ entry }) => entry.slice(0, -3) }) }),
  docs: defineCollection({
    loader: docsLoader(),
    schema: docsSchema({ extend: z.object({ source: z.string().optional(), device: z.string().optional() }) }),
  }),
};
