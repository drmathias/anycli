// SPDX-FileCopyrightText: 2026 Adam Shirt <adamshirt@outlook.com>
//
// SPDX-License-Identifier: MIT

const siteRoot = document.querySelector('meta[name="docfx:rel"]')?.content ?? '';
const isVersionDocs = /\/v\d+\//.test(window.location.pathname);
const versions = `${siteRoot}${isVersionDocs ? '../' : ''}versions.json`;
const locales = `${siteRoot}${isVersionDocs ? '../' : ''}locales.json`;

export default {
  versions,
  locales,
  iconLinks: [
    {
      icon: 'github',
      href: 'https://github.com/drmathias/anycli',
      title: 'GitHub'
    }
  ],
  start: () => {
    const staticNav = document.querySelector('.anycli-static-nav');
    if (staticNav) {
      for (const link of staticNav.querySelectorAll('a[data-active-path]')) {
        const activePath = link.dataset.activePath;
        if (activePath && window.location.pathname.includes(activePath)) {
          link.classList.add('active');
          link.setAttribute('aria-current', 'page');
        }
      }
      return;
    }

    const navbar = document.getElementById('navbar');
    if (!navbar) {
      return;
    }

    const addNavLink = (menu, config) => {
      if (menu.querySelector(`[data-nav-key="${config.key}"]`)) {
        return;
      }

      const rel = document.querySelector('meta[name="docfx:rel"]')?.content ?? '';
      const isActive = window.location.pathname.includes(config.activePath);
      const item = document.createElement('li');
      item.className = 'nav-item';

      const link = document.createElement('a');
      link.className = `nav-link${isActive ? ' active' : ''}`;
      link.href = `${rel}${config.href}`;
      link.textContent = config.text;
      link.dataset.navKey = config.key;

      if (isActive) {
        link.setAttribute('aria-current', 'page');
      }

      item.append(link);
      menu.append(item);
    };

    const addNavLinks = () => {
      const menu = navbar.querySelector('.navbar-nav');
      if (!menu) {
        return;
      }

      addNavLink(menu, {
        key: 'api-reference',
        text: 'API Reference',
        href: 'api/AnyCli.html',
        activePath: '/api/'
      });

      addNavLink(menu, {
        key: 'changelog',
        text: 'Changelog',
        href: 'changelog.html',
        activePath: '/changelog'
      });
    };

    new MutationObserver(addNavLinks).observe(
      navbar,
      { childList: true, subtree: true });
  }
};
