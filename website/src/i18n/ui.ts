import en from '../../../content/localization/en.json';
import config from '../../../config/site.json';

export const defaultLanguage = config.locales.root.lang;
export type Key = keyof typeof en.ui;

// Register future catalogs beside English. Missing entries fall back to the source language.
const catalogs: Record<string, typeof en> = { en };
export const catalog = (lang = defaultLanguage) => catalogs[lang] ?? en;
export const texts = (lang?: string) => catalog(lang).ui;
export const category = (name: string, lang?: string) => {
  const names: Record<string, string> = catalog(lang).categories;
  return names[name] ?? name.replace(/([a-z])([A-Z])/g, '$1 $2');
};
export const homePath = (base: string, lang = defaultLanguage) =>
  lang === defaultLanguage || !Object.hasOwn(catalogs, lang) ? base : `${base}/${lang}`;
