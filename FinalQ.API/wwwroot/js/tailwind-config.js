// Maps Tailwind's colours to the FinalQ tokens so the signed-in app matches the public pages.
tailwind.config = {
  darkMode: 'class',
  theme: {
    extend: {
      colors: {
        brand: { DEFAULT: 'rgb(var(--brand-rgb) / <alpha-value>)', hover: '#402FB5', light: '#ECEAFB', dark: '#121735' },
        ai: { DEFAULT: '#8B7CF6', soft: '#F1F0FB' },
        slate: {
          50: '#F7F7FC', 100: '#EEEFF7', 200: '#E2E2EF', 300: '#C9CBDD', 400: '#A7AEC2', 500: '#6B7190',
          600: '#4B5170', 700: '#2B3551', 800: '#202A45', 900: '#171F38', 950: '#090C18'
        }
      },
      fontFamily: {
        sans: ['Inter', 'IBM Plex Sans Arabic', 'system-ui', 'sans-serif'],
        arabic: ['IBM Plex Sans Arabic', 'Inter', 'sans-serif']
      }
    }
  }
};
