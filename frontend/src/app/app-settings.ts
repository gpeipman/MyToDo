export interface AppSettings {
  apiUrl: string;
}

export const defaultAppSettings: AppSettings = {
  apiUrl: 'http://localhost:5088',
};

let appSettings: AppSettings = { ...defaultAppSettings };

export function getAppSettings(): AppSettings {
  return appSettings;
}

export async function loadAppSettings(): Promise<AppSettings> {
  try {
    const response = await fetch('/app-settings.json', { cache: 'no-store' });
    if (!response.ok) return appSettings;
    const data = (await response.json()) as Partial<AppSettings>;
    appSettings = {
      ...defaultAppSettings,
      ...(typeof data.apiUrl === 'string' && data.apiUrl.trim() ? { apiUrl: data.apiUrl.trim() } : {}),
    };
  } catch {
    // Keep defaults when the settings file is unavailable.
  }
  return appSettings;
}
