/** The languages of a browser that need another translation than the one with the same beginning. */
const special = [[/^zh-(hant|tw|hk|mo)\b/i, 'zh-TW'], [/^zh\b/i, 'zh-CN'], [/^es-(?!es\b)/i, 'es-419'], [/^pt-br\b/i, 'pt-BR'], [/^(nb|nn)\b/i, 'no']];

/** The first language of the reader that the release notes have. English is one of them, so an English reader stays on the page. */
export function choose(wanted, codes) {
  for (const language of wanted) {
    const code = special.find(([form]) => form.test(language))?.[1] ?? language.split('-')[0].toLowerCase();
    if (codes.includes(code)) return code;
  }
  return 'en';
}

export const place = (version, code) => `releases/${version}/${code === 'en' ? '' : code.toLowerCase() + '/'}`;
