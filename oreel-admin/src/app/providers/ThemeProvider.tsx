import { createContext, useContext, type ReactNode } from 'react';
import '../../styles/tokens.css';

const ThemeContext = createContext<null>(null);

export function ThemeProvider({ children }: { children: ReactNode }) {
  return <ThemeContext.Provider value={null}>{children}</ThemeContext.Provider>;
}

export function useTheme() {
  return useContext(ThemeContext);
}
