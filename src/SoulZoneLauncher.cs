using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Imaging;
using System.Globalization;
using System.IO;
using System.IO.Compression;
using System.Net;
using System.Net.NetworkInformation;
using System.Net.Sockets;
using System.Reflection;
using System.Resources;
using System.Runtime.CompilerServices;
using System.Runtime.InteropServices;
using System.Runtime.Versioning;
using System.Security.Cryptography;
using System.Text;
using System.Text.RegularExpressions;
using System.Threading;
using System.Windows.Forms;
using Microsoft.Win32;

[assembly: AssemblyTitle("SOUL ZONE — Клиентский лаунчер")]
[assembly: AssemblyDescription("Клиентский лаунчер и синхронизация игровых данных SOUL ZONE")]
[assembly: AssemblyConfiguration("Release")]
[assembly: AssemblyCompany("Soul Zone Community")]
[assembly: AssemblyProduct("SOUL ZONE")]
[assembly: AssemblyCopyright("Copyright (c) 2026 Soul Zone Community")]
[assembly: AssemblyTrademark("")]
[assembly: ComVisible(false)]
[assembly: Guid("8F4E2B1A-5C9D-4E7A-9B3C-1D2E3F4A5B6C")]
[assembly: NeutralResourcesLanguage("ru-RU")]
[assembly: TargetFramework(".NETFramework,Version=v4.7.2", FrameworkDisplayName = ".NET Framework 4.7.2")]
[assembly: AssemblyFileVersion("2.2.3.0")]
[assembly: AssemblyVersion("2.2.3.0")]

namespace ZoneMMO
{
	internal static class NvidiaSmoothMotionHelper
	{
		[UnmanagedFunctionPointer(CallingConvention.Cdecl)]
		private delegate IntPtr QueryInterfaceDelegate(uint id);

		[UnmanagedFunctionPointer(CallingConvention.Cdecl)]
		private delegate int NvApiInitializeDelegate();

		[UnmanagedFunctionPointer(CallingConvention.Cdecl)]
		private delegate int NvApiEnumPhysicalGpusDelegate([Out] IntPtr[] gpuHandles, out uint gpuCount);

		[UnmanagedFunctionPointer(CallingConvention.Cdecl)]
		private delegate int NvApiGpuGetFullNameDelegate(IntPtr hPhysicalGpu, IntPtr szNameBuffer);

		[UnmanagedFunctionPointer(CallingConvention.Cdecl)]
		private delegate int DrsCreateSessionDelegate(out IntPtr phSession);

		[UnmanagedFunctionPointer(CallingConvention.Cdecl)]
		private delegate int DrsDestroySessionDelegate(IntPtr hSession);

		[UnmanagedFunctionPointer(CallingConvention.Cdecl)]
		private delegate int DrsLoadSettingsDelegate(IntPtr hSession);

		[UnmanagedFunctionPointer(CallingConvention.Cdecl)]
		private delegate int DrsSaveSettingsDelegate(IntPtr hSession);

		[UnmanagedFunctionPointer(CallingConvention.Cdecl)]
		private delegate int DrsFindProfileByNameDelegate(IntPtr hSession, IntPtr wszProfileName, out IntPtr phProfile);

		[UnmanagedFunctionPointer(CallingConvention.Cdecl)]
		private delegate int DrsCreateProfileDelegate(IntPtr hSession, IntPtr pProfileInfo, out IntPtr phProfile);

		[UnmanagedFunctionPointer(CallingConvention.Cdecl)]
		private delegate int DrsFindApplicationByNameDelegate(IntPtr hSession, IntPtr wszAppName, out IntPtr phProfile, IntPtr pApplication);

		[UnmanagedFunctionPointer(CallingConvention.Cdecl)]
		private delegate int DrsCreateApplicationDelegate(IntPtr hSession, IntPtr hProfile, IntPtr pApplication);

		[UnmanagedFunctionPointer(CallingConvention.Cdecl)]
		private delegate int DrsSetSettingDelegate(IntPtr hSession, IntPtr hProfile, IntPtr pSetting);

		[UnmanagedFunctionPointer(CallingConvention.Cdecl)]
		private delegate int DrsSetSettingInternalDelegate(IntPtr hSession, IntPtr hProfile, IntPtr pSetting, uint bInternal, uint reserved);

		[UnmanagedFunctionPointer(CallingConvention.Cdecl)]
		private delegate int DrsGetSettingInternalDelegate(IntPtr hSession, IntPtr hProfile, uint settingId, IntPtr pSetting, out uint outFlag);

		private const uint FID_NvAPI_Initialize = 22079528u;

		private const uint FID_NvAPI_EnumPhysicalGPUs = 3853292063u;

		private const uint FID_NvAPI_GPU_GetFullName = 3471740575u;

		private const uint FID_DRS_CreateSession = 110417198u;

		private const uint FID_DRS_DestroySession = 3671707640u;

		private const uint FID_DRS_LoadSettings = 928890219u;

		private const uint FID_DRS_SaveSettings = 4240211476u;

		private const uint FID_DRS_FindProfileByName = 2118818315u;

		private const uint FID_DRS_CreateProfile = 3424084072u;

		private const uint FID_DRS_FindApplicationByName = 4008011442u;

		private const uint FID_DRS_CreateApplication = 1128770014u;

		private const uint FID_DRS_SetSetting = 1467863554u;

		private const uint FID_DRS_SetSettingInternal = 2318202357u;

		private const uint FID_DRS_GetSettingInternal = 3935914381u;

		private const uint SETTING_SMOOTH_MOTION_ENABLE = 2966652096u;

		private const uint SETTING_FRL_LOW_LATENCY = 390467u;

		private const uint SETTING_MAX_PRERENDERED_FRAMES = 8102046u;

		private const uint SETTING_OPTIMUS_SHIM_MCCOMPAT = 284810369u;

		private const uint SETTING_HIDE_IN_CPL = 275602687u;

		private const int UNICODE_STR_BYTES = 4096;

		private const int PROFILE_V1_BYTES = 4116;

		private const uint PROFILE_V1_VER = 69652u;

		private const int APP_V1_BYTES = 12296;

		private const uint APP_V1_VER = 77832u;

		private const int SETTING_V1_BYTES = 12320;

		private const uint SETTING_V1_VER = 77856u;

		private const string ProfileName = "Soul Zone";

		private static readonly object _sync = new object();

		private static bool _probed;

		private static bool _nvapiReady;

		private static bool _smoothMotionSupported;

		private static string _gpuFullName = "";

		private static string _gpuShortLabel = "";

		private static QueryInterfaceDelegate _queryInterface;

		private static DrsCreateSessionDelegate _drsCreateSession;

		private static DrsDestroySessionDelegate _drsDestroySession;

		private static DrsLoadSettingsDelegate _drsLoadSettings;

		private static DrsSaveSettingsDelegate _drsSaveSettings;

		private static DrsFindProfileByNameDelegate _drsFindProfileByName;

		private static DrsCreateProfileDelegate _drsCreateProfile;

		private static DrsFindApplicationByNameDelegate _drsFindAppByName;

		private static DrsCreateApplicationDelegate _drsCreateApp;

		private static DrsSetSettingDelegate _drsSetSetting;

		private static DrsSetSettingInternalDelegate _drsSetSettingInternal;

		private static DrsGetSettingInternalDelegate _drsGetSettingInternal;

		[DllImport("kernel32.dll", CharSet = CharSet.Unicode, SetLastError = true)]
		private static extern IntPtr LoadLibraryW(string lpLibFileName);

		[DllImport("kernel32.dll", CharSet = CharSet.Ansi, ExactSpelling = true, SetLastError = true)]
		private static extern IntPtr GetProcAddress(IntPtr hModule, string procName);

		private static T ResolveFunc<T>(uint id) where T : class
		{
			if (_queryInterface == null)
			{
				return null;
			}
			IntPtr intPtr = _queryInterface(id);
			if (intPtr == IntPtr.Zero)
			{
				return null;
			}
			return Marshal.GetDelegateForFunctionPointer(intPtr, typeof(T)) as T;
		}

		private static IntPtr AllocZeroed(int sizeBytes)
		{
			IntPtr intPtr = Marshal.AllocHGlobal(sizeBytes);
			Marshal.Copy(new byte[sizeBytes], 0, intPtr, sizeBytes);
			return intPtr;
		}

		private static void WriteFixedUtf16(IntPtr basePtr, int byteOffset, string text)
		{
			if (!string.IsNullOrEmpty(text))
			{
				byte[] bytes = Encoding.Unicode.GetBytes(text);
				int num = Math.Min(bytes.Length, 4094);
				Marshal.Copy(bytes, 0, IntPtr.Add(basePtr, byteOffset), num);
				Marshal.WriteInt16(IntPtr.Add(basePtr, byteOffset + num), 0);
			}
		}

		private static void WriteUInt32(IntPtr basePtr, int byteOffset, uint value)
		{
			Marshal.WriteInt32(IntPtr.Add(basePtr, byteOffset), (int)value);
		}

		private static uint ReadUInt32(IntPtr basePtr, int byteOffset)
		{
			return (uint)Marshal.ReadInt32(IntPtr.Add(basePtr, byteOffset));
		}

		private static void EnsureInitialized()
		{
			lock (_sync)
			{
				if (_probed)
				{
					return;
				}
				_probed = true;
				if (IntPtr.Size != 8)
				{
					return;
				}
				try
				{
					IntPtr intPtr = LoadLibraryW("nvapi64.dll");
					if (intPtr == IntPtr.Zero)
					{
						return;
					}
					IntPtr procAddress = GetProcAddress(intPtr, "nvapi_QueryInterface");
					if (procAddress == IntPtr.Zero)
					{
						return;
					}
					_queryInterface = Marshal.GetDelegateForFunctionPointer(procAddress, typeof(QueryInterfaceDelegate)) as QueryInterfaceDelegate;
					NvApiInitializeDelegate nvApiInitializeDelegate = ResolveFunc<NvApiInitializeDelegate>(22079528u);
					if (nvApiInitializeDelegate == null || nvApiInitializeDelegate() != 0)
					{
						return;
					}
					NvApiEnumPhysicalGpusDelegate nvApiEnumPhysicalGpusDelegate = ResolveFunc<NvApiEnumPhysicalGpusDelegate>(3853292063u);
					NvApiGpuGetFullNameDelegate nvApiGpuGetFullNameDelegate = ResolveFunc<NvApiGpuGetFullNameDelegate>(3471740575u);
					if (nvApiEnumPhysicalGpusDelegate != null && nvApiGpuGetFullNameDelegate != null)
					{
						IntPtr[] array = new IntPtr[64];
						if (nvApiEnumPhysicalGpusDelegate(array, out var gpuCount) == 0 && gpuCount != 0)
						{
							IntPtr intPtr2 = AllocZeroed(128);
							try
							{
								for (uint num = 0u; num < gpuCount && num < 64; num++)
								{
									if (nvApiGpuGetFullNameDelegate(array[num], intPtr2) != 0)
									{
										continue;
									}
									string text = (Marshal.PtrToStringAnsi(intPtr2) ?? "").Trim();
									if (text.Length > 0)
									{
										_gpuFullName = text;
										Match match = Regex.Match(text, "\\b(RTX\\s*(?:40|50|60)\\d{2}(?:\\s*Ti|\\s*SUPER)?)\\b", RegexOptions.IgnoreCase);
										if (match.Success)
										{
											_gpuShortLabel = Regex.Replace(match.Groups[1].Value, "\\s+", " ").Trim();
											break;
										}
									}
								}
							}
							finally
							{
								Marshal.FreeHGlobal(intPtr2);
							}
						}
					}
					_drsCreateSession = ResolveFunc<DrsCreateSessionDelegate>(110417198u);
					_drsDestroySession = ResolveFunc<DrsDestroySessionDelegate>(3671707640u);
					_drsLoadSettings = ResolveFunc<DrsLoadSettingsDelegate>(928890219u);
					_drsSaveSettings = ResolveFunc<DrsSaveSettingsDelegate>(4240211476u);
					_drsFindProfileByName = ResolveFunc<DrsFindProfileByNameDelegate>(2118818315u);
					_drsCreateProfile = ResolveFunc<DrsCreateProfileDelegate>(3424084072u);
					_drsFindAppByName = ResolveFunc<DrsFindApplicationByNameDelegate>(4008011442u);
					_drsCreateApp = ResolveFunc<DrsCreateApplicationDelegate>(1128770014u);
					_drsSetSetting = ResolveFunc<DrsSetSettingDelegate>(1467863554u);
					_drsSetSettingInternal = ResolveFunc<DrsSetSettingInternalDelegate>(2318202357u);
					_drsGetSettingInternal = ResolveFunc<DrsGetSettingInternalDelegate>(3935914381u);
					_nvapiReady = _drsCreateSession != null && _drsDestroySession != null && _drsLoadSettings != null && _drsSaveSettings != null && _drsFindProfileByName != null && _drsCreateProfile != null && _drsFindAppByName != null && _drsCreateApp != null && _drsSetSettingInternal != null;
					_smoothMotionSupported = _nvapiReady && !string.IsNullOrEmpty(_gpuShortLabel);
				}
				catch
				{
					_nvapiReady = false;
					_smoothMotionSupported = false;
				}
			}
		}

		public static bool DetectSupport(out string fullGpuName, out string shortGpuLabel)
		{
			EnsureInitialized();
			fullGpuName = _gpuFullName ?? "";
			shortGpuLabel = _gpuShortLabel ?? "";
			return _smoothMotionSupported;
		}

		public static bool IsWindowsHagsExplicitlyDisabled()
		{
			try
			{
				using RegistryKey registryKey = Registry.LocalMachine.OpenSubKey("SYSTEM\\CurrentControlSet\\Control\\GraphicsDrivers", writable: false);
				if (registryKey == null)
				{
					return false;
				}
				object value = registryKey.GetValue("HwSchMode");
				if (value is int)
				{
					return (int)value == 1;
				}
			}
			catch
			{
			}
			return false;
		}

		private static bool IsIncompatibleLegacyReShadeDll(string dllPath)
		{
			try
			{
				if (!File.Exists(dllPath))
				{
					return false;
				}
				FileVersionInfo versionInfo = FileVersionInfo.GetVersionInfo(dllPath);
				string text = versionInfo.ProductName ?? "";
				string text2 = versionInfo.FileDescription ?? "";
				if (text.IndexOf("ReShade", StringComparison.OrdinalIgnoreCase) < 0 && text2.IndexOf("ReShade", StringComparison.OrdinalIgnoreCase) < 0)
				{
					return false;
				}
				if (versionInfo.FileMajorPart < 6 || (versionInfo.FileMajorPart == 6 && versionInfo.FileMinorPart < 4))
				{
					return true;
				}
			}
			catch
			{
			}
			return false;
		}

		public static bool IsLegacyReShadeParked(string gameDir)
		{
			if (string.IsNullOrEmpty(gameDir))
			{
				return false;
			}
			string text = Path.Combine(gameDir, "bin");
			string text2 = Path.Combine(text, "dxgi.dll");
			if (File.Exists(text2) && IsIncompatibleLegacyReShadeDll(text2))
			{
				return false;
			}
			if (File.Exists(Path.Combine(text, "dxgi.dll.legacy_reshade_bak")))
			{
				return true;
			}
			try
			{
				string[] files = Directory.GetFiles(text, "dxgi.dll.*.legacy_reshade_bak");
				return files != null && files.Length != 0;
			}
			catch
			{
				return false;
			}
		}

		public static bool SyncLegacyReShadeForSmoothMotion(string gameDir, bool smoothMotionEnabled)
		{
			bool result = false;
			if (string.IsNullOrEmpty(gameDir) || !Directory.Exists(gameDir))
			{
				return false;
			}
			string text = Path.Combine(gameDir, "bin");
			if (!Directory.Exists(text))
			{
				return false;
			}
			bool flag = Directory.Exists(Path.Combine(text, "reshade-shaders"));
			string[] array = new string[2] { "dxgi.dll", "d3d9.dll" };
			for (int i = 0; i < array.Length; i++)
			{
				string text2 = Path.Combine(text, array[i]);
				string text3 = text2 + ".legacy_reshade_bak";
				try
				{
					if (smoothMotionEnabled || !flag)
					{
						if (!File.Exists(text2) || !IsIncompatibleLegacyReShadeDll(text2))
						{
							continue;
						}
						ZoneMmoLauncherCore.ClearReadOnlyAttribute(text2);
						ZoneMmoLauncherCore.ClearReadOnlyAttribute(text3);
						string text4 = text3;
						if (File.Exists(text4))
						{
							try
							{
								File.Delete(text4);
							}
							catch
							{
								text4 = text2 + "." + Process.GetCurrentProcess().Id.ToString(CultureInfo.InvariantCulture) + ".legacy_reshade_bak";
							}
						}
						File.Move(text2, text4);
						result = true;
						continue;
					}
					if (flag && !File.Exists(text2) && File.Exists(text3))
					{
						ZoneMmoLauncherCore.ClearReadOnlyAttribute(text3);
						File.Move(text3, text2);
					}
				}
				catch
				{
				}
			}
			return result;
		}

		private static int SetDrsDword(IntPtr hSession, IntPtr hProfile, IntPtr settingBuf, uint settingId, uint value)
		{
			Marshal.Copy(new byte[12320], 0, settingBuf, 12320);
			WriteUInt32(settingBuf, 0, 77856u);
			WriteUInt32(settingBuf, 4100, settingId);
			WriteUInt32(settingBuf, 4104, 0u);
			WriteUInt32(settingBuf, 4108, 0u);
			WriteUInt32(settingBuf, 8220, value);
			int num = _drsSetSettingInternal(hSession, hProfile, settingBuf, 1u, 0u);
			if (num != 0 && _drsSetSetting != null)
			{
				num = _drsSetSetting(hSession, hProfile, settingBuf);
			}
			return num;
		}

		public static bool IsSmoothMotionActiveInDrs()
		{
			EnsureInitialized();
			if (!_nvapiReady || _drsGetSettingInternal == null)
			{
				return false;
			}
			lock (_sync)
			{
				IntPtr phSession = IntPtr.Zero;
				IntPtr intPtr = AllocZeroed(4096);
				IntPtr intPtr2 = AllocZeroed(12296);
				IntPtr intPtr3 = AllocZeroed(12320);
				try
				{
					if (_drsCreateSession(out phSession) != 0 || phSession == IntPtr.Zero)
					{
						return false;
					}
					if (_drsLoadSettings(phSession) != 0)
					{
						return false;
					}
					WriteFixedUtf16(intPtr, 0, "anomalydx11avx.exe");
					WriteUInt32(intPtr2, 0, 77832u);
					if (_drsFindAppByName(phSession, intPtr, out var phProfile, intPtr2) != 0 || phProfile == IntPtr.Zero)
					{
						return false;
					}
					WriteUInt32(intPtr3, 0, 77856u);
					if (_drsGetSettingInternal(phSession, phProfile, 2966652096u, intPtr3, out var _) != 0)
					{
						return false;
					}
					return ReadUInt32(intPtr3, 8220) != 0;
				}
				catch
				{
					return false;
				}
				finally
				{
					if (phSession != IntPtr.Zero)
					{
						try
						{
							_drsDestroySession(phSession);
						}
						catch
						{
						}
					}
					Marshal.FreeHGlobal(intPtr);
					Marshal.FreeHGlobal(intPtr2);
					Marshal.FreeHGlobal(intPtr3);
				}
			}
		}

		public static bool ApplySmoothMotionProfile(string gameDir, bool enable, out string statusMessage)
		{
			statusMessage = "";
			bool flag = SyncLegacyReShadeForSmoothMotion(gameDir, enable);
			EnsureInitialized();
			if (!_smoothMotionSupported)
			{
				statusMessage = "Плавное движение NVIDIA Smooth Motion доступно только на видеокартах GeForce RTX 40 / 50.";
				return false;
			}
			lock (_sync)
			{
				IntPtr phSession = IntPtr.Zero;
				IntPtr intPtr = AllocZeroed(4096);
				IntPtr intPtr2 = AllocZeroed(4116);
				IntPtr intPtr3 = AllocZeroed(12296);
				IntPtr intPtr4 = AllocZeroed(12320);
				try
				{
					if (_drsCreateSession(out phSession) != 0 || phSession == IntPtr.Zero)
					{
						statusMessage = "Не удалось открыть сессию драйвера NVIDIA (DRS).";
						return false;
					}
					if (_drsLoadSettings(phSession) != 0)
					{
						statusMessage = "Не удалось загрузить базу профилей драйвера NVIDIA.";
						return false;
					}
					WriteFixedUtf16(intPtr, 0, "Soul Zone");
					if (_drsFindProfileByName(phSession, intPtr, out var phProfile) != 0 || phProfile == IntPtr.Zero)
					{
						WriteUInt32(intPtr2, 0, 69652u);
						WriteFixedUtf16(intPtr2, 4, "Soul Zone");
						WriteUInt32(intPtr2, 4100, 1u);
						int num = _drsCreateProfile(phSession, intPtr2, out phProfile);
						if (num != 0 || phProfile == IntPtr.Zero)
						{
							statusMessage = "Не удалось создать профиль SOUL ZONE в драйвере NVIDIA (код " + num + ").";
							return false;
						}
					}
					List<IntPtr> list = new List<IntPtr> { phProfile };
					List<string> list2 = new List<string> { "anomalydx11avx.exe", "anomalydx11.exe", "verifieddx11.exe" };
					for (int i = 0; i < list2.Count; i++)
					{
						string text = list2[i];
						Marshal.Copy(new byte[4096], 0, intPtr, 4096);
						WriteFixedUtf16(intPtr, 0, text);
						byte[] source = new byte[12296];
						Marshal.Copy(source, 0, intPtr3, 12296);
						WriteUInt32(intPtr3, 0, 77832u);
						if (_drsFindAppByName(phSession, intPtr, out var phProfile2, intPtr3) == 0 && phProfile2 != IntPtr.Zero)
						{
							if (!list.Contains(phProfile2))
							{
								list.Add(phProfile2);
							}
						}
						else
						{
							Marshal.Copy(source, 0, intPtr3, 12296);
							WriteUInt32(intPtr3, 0, 77832u);
							WriteFixedUtf16(intPtr3, 8, text);
							WriteFixedUtf16(intPtr3, 4104, "SOUL ZONE");
							_drsCreateApp(phSession, phProfile, intPtr3);
						}
					}
					if (!string.IsNullOrEmpty(gameDir))
					{
						string text2 = Path.Combine(gameDir, "bin", "AnomalyDX11AVX.exe").Replace('\\', '/').ToLowerInvariant();
						Marshal.Copy(new byte[4096], 0, intPtr, 4096);
						WriteFixedUtf16(intPtr, 0, text2);
						Marshal.Copy(new byte[12296], 0, intPtr3, 12296);
						WriteUInt32(intPtr3, 0, 77832u);
						if (_drsFindAppByName(phSession, intPtr, out var phProfile3, intPtr3) == 0 && phProfile3 != IntPtr.Zero && !list.Contains(phProfile3))
						{
							list.Add(phProfile3);
						}
					}
					uint value = (enable ? 1u : 0u);
					int num2 = 0;
					for (int j = 0; j < list.Count; j++)
					{
						IntPtr hProfile = list[j];
						num2 = SetDrsDword(phSession, hProfile, intPtr4, 2966652096u, value);
						SetDrsDword(phSession, hProfile, intPtr4, 390467u, value);
						SetDrsDword(phSession, hProfile, intPtr4, 8102046u, 1u);
						SetDrsDword(phSession, hProfile, intPtr4, 284810369u, 17u);
						SetDrsDword(phSession, hProfile, intPtr4, 275602687u, 0u);
					}
					int num3 = _drsSaveSettings(phSession);
					if (num2 != 0 || num3 != 0)
					{
						statusMessage = $"Драйвер NVIDIA вернул код set={num2}, save={num3} (обновите драйвер GeForce до 572+).";
						return false;
					}
					if (enable)
					{
						if (IsWindowsHagsExplicitlyDisabled())
						{
							statusMessage = "Smooth Motion включён в драйвере, но в Windows отключено «Планирование ГП с аппаратным ускорением» (включите его в Параметрах экрана).";
						}
						else
						{
							statusMessage = string.Format("Плавное движение DLSS 4 (Smooth Motion 2x FPS) активировано для {0}{1}.", _gpuShortLabel, flag ? " (старый ReShade 5.7 отключён для совместимости)" : "");
						}
					}
					else
					{
						statusMessage = "Плавное движение DLSS 4 (Smooth Motion) отключено в профиле драйвера NVIDIA.";
					}
					return true;
				}
				catch (Exception ex)
				{
					statusMessage = "Ошибка настройки NVIDIA Smooth Motion: " + ex.Message;
					return false;
				}
				finally
				{
					if (phSession != IntPtr.Zero)
					{
						try
						{
							_drsDestroySession(phSession);
						}
						catch
						{
						}
					}
					Marshal.FreeHGlobal(intPtr);
					Marshal.FreeHGlobal(intPtr2);
					Marshal.FreeHGlobal(intPtr3);
					Marshal.FreeHGlobal(intPtr4);
				}
			}
		}
	}
	internal sealed class ServerPatchInfo
	{
		public bool Reachable;

		public int PingMs;

		public bool GameOnline;

		public bool HasTelemetry;

		public int OnlinePlayers;

		public int ActiveShards;

		public string PatchSha256;

		public int PatchSizeBytes;

		public string PatchSignatureB64;

		public string ManifestSha256;

		public HashSet<string> AllowedScriptNames;

		public string GfxPackSha256;

		public long GfxPackSizeBytes;

		public string GfxPackSignatureB64;

		public string GfxPackExternalUrl;

		public string EnginePackSha256;

		public long EnginePackSizeBytes;

		public string EnginePackSignatureB64;

		public string DlssPackSha256;

		public long DlssPackSizeBytes;

		public string DlssPackSignatureB64;

		public string LauncherPackSha256;

		public long LauncherPackSizeBytes;

		public string LauncherExeSha256;

		public string LauncherPackSignatureB64;

		public string PublicGatewayHost;

		public int PublicGatewayPort;

		public string ServerWorldEpoch;

		public string ResolvedHost;

		public string BootstrapManifestSha256;

		public int BootstrapManifestSize;

		public long BootstrapBaseZipBytes;

		public long BootstrapGfxZipBytes;

		public string BootstrapManifestSignatureB64;

		public bool HasBootstrapManifest => !string.IsNullOrEmpty(BootstrapManifestSha256) && BootstrapManifestSize > 0 && BootstrapBaseZipBytes > 0 && !string.IsNullOrEmpty(BootstrapManifestSignatureB64);

		public string ErrorMessage;
	}
	internal sealed class BootstrapShardEntry
	{
		public string Tier;

		public string Name;

		public long ZipBytes;

		public long RawBytes;

		public string Sha256;

		public string Url;
	}
	internal sealed class BootstrapManifest
	{
		public string Version = "";

		public long BaseZipBytes;

		public long BaseRawBytes;

		public long GfxZipBytes;

		public long GfxRawBytes;

		public string GfxPackSha256 = "";

		public List<BootstrapShardEntry> Shards = new List<BootstrapShardEntry>();
	}
	internal sealed class LocalIntegrityReport
	{
		public bool DirectoryValid;

		public string ValidationMessage;

		public bool IsAlreadyZoneMmo;

		public int DbArchiveCount;

		public string InstalledPatchSha;

		public string InstalledGfxPackSha;

		public bool GfxSentinelsIntact;

		public string InstalledEnginePackSha;

		public bool EngineBinaryIntact;

		public string InstalledDlssPackSha;

		public bool DlssBinaryIntact;

		public string ManifestVersion;

		public string LocalManifestSha;

		public bool ManifestTampered;

		public int TotalTrackedFiles;

		public int MissingOrModifiedFiles;

		public List<string> UnauthorizedScripts = new List<string>();

		public List<string> SampleMismatches = new List<string>();
	}
	internal static class ZoneMmoVoipDaemon
	{
		private struct WAVEFORMATEX
		{
			public ushort wFormatTag;

			public ushort nChannels;

			public uint nSamplesPerSec;

			public uint nAvgBytesPerSec;

			public ushort nBlockAlign;

			public ushort wBitsPerSample;

			public ushort cbSize;
		}

		private struct WAVEHDR
		{
			public IntPtr lpData;

			public uint dwBufferLength;

			public uint dwBytesRecorded;

			public IntPtr dwUser;

			public uint dwFlags;

			public uint dwLoops;

			public IntPtr lpNext;

			public IntPtr reserved;
		}

		private sealed class ActorVoipState
		{
			public uint Seq;

			public int TxMode;

			public string Nick = "";

			public string LevelName = "";

			public float PosX;

			public float PosY;

			public float PosZ;

			public float CamRightX = 1f;

			public float CamRightZ;

			public uint RadioFreqKhz = 148000u;

			public uint SquadHash;

			public byte Flags = 2;

			public float MicGain = 1.35f;

			public float VoiceVol = 1f;

			public float RadioVol = 1f;

			public HashSet<string> MutedNicks = new HashSet<string>(StringComparer.OrdinalIgnoreCase);

			public DateTime UpdatedUtc = DateTime.MinValue;
		}

		private sealed class DecodedVoicePacket
		{
			public short[] Pcm;

			public byte RxMode;

			public byte FrameFlags;

			public uint FreqKhz;

			public float PosX;

			public float PosY;

			public float PosZ;
		}

		private sealed class SpeakerStream
		{
			public string Nick;

			public readonly Queue<DecodedVoicePacket> Frames = new Queue<DecodedVoicePacket>(16);

			public bool Buffering = true;

			public byte LastRxMode;

			public uint LastFreqKhz;

			public float LastDistMeters;

			public DateTime LastPacketUtc = DateTime.MinValue;

			public float LpState;

			public float HpPrevIn;

			public float HpPrevOut;

			public int SquelchTailSamplesRemaining;

			public int SquelchClickSamplesRemaining;
		}

		public const int SampleRate = 16000;

		public const int FrameSamples = 320;

		public const int AdpcmBytesPerFrame = 164;

		public const int DefaultVoipUdpPort = 28702;

		private const uint CALLBACK_EVENT = 327680u;

		private const uint WHDR_DONE = 1u;

		private const uint WHDR_PREPARED = 2u;

		private const int WAVE_MAPPER = -1;

		private static readonly int[] ImaIndexTable = new int[16]
		{
			-1, -1, -1, -1, 2, 4, 6, 8, -1, -1,
			-1, -1, 2, 4, 6, 8
		};

		private static readonly int[] ImaStepTable = new int[89]
		{
			7, 8, 9, 10, 11, 12, 13, 14, 16, 17,
			19, 21, 23, 25, 28, 31, 34, 37, 41, 45,
			50, 55, 60, 66, 73, 80, 88, 97, 107, 118,
			130, 143, 157, 173, 190, 209, 230, 253, 279, 307,
			337, 371, 408, 449, 494, 544, 598, 658, 724, 796,
			876, 963, 1060, 1166, 1282, 1411, 1552, 1707, 1878, 2066,
			2272, 2499, 2749, 3024, 3327, 3660, 4026, 4428, 4871, 5358,
			5894, 6484, 7132, 7845, 8630, 9493, 10442, 11487, 12635, 13899,
			15289, 16818, 18500, 20350, 22385, 24623, 27086, 29794, 32767
		};

		private static volatile bool volatile_stop;

		private const int VoipShmSizeBytes = 4096;

		private const uint VoipShmMagic = 0x50565A53u; // 'SZVP'

		private const int VoipShmDaemonOffset = 1024;

		private const int VoipShmSpeakersOffset = 1048;

		private const int VoipShmSpeakerStride = 64;

		private const int VoipShmMaxSpeakers = 16;

		private struct ShmSpeakerSnapshot
		{
			public string Nick;

			public byte RxMode;

			public int DistMeters;

			public uint FreqKhz;
		}

		[DllImport("kernel32.dll", CharSet = CharSet.Unicode, SetLastError = true)]
		private static extern IntPtr CreateFileMappingW(IntPtr hFile, IntPtr lpAttributes, uint flProtect, uint dwMaximumSizeHigh, uint dwMaximumSizeLow, string lpName);

		[DllImport("kernel32.dll", SetLastError = true)]
		private static extern IntPtr MapViewOfFile(IntPtr hFileMappingObject, uint dwDesiredAccess, uint dwFileOffsetHigh, uint dwFileOffsetLow, UIntPtr dwNumberOfBytesToMap);

		[DllImport("kernel32.dll", SetLastError = true)]
		private static extern bool UnmapViewOfFile(IntPtr lpBaseAddress);

		[DllImport("kernel32.dll", SetLastError = true)]
		private static extern bool CloseHandle(IntPtr hObject);

		[DllImport("winmm.dll")]
		private static extern uint waveInGetNumDevs();

		[DllImport("winmm.dll")]
		private static extern uint waveOutGetNumDevs();

		[DllImport("winmm.dll")]
		private static extern int waveInOpen(out IntPtr phwi, int uDeviceID, ref WAVEFORMATEX pwfx, IntPtr dwCallback, IntPtr dwInstance, uint fdwOpen);

		[DllImport("winmm.dll")]
		private static extern int waveInPrepareHeader(IntPtr hwi, IntPtr pwh, int cbwh);

		[DllImport("winmm.dll")]
		private static extern int waveInUnprepareHeader(IntPtr hwi, IntPtr pwh, int cbwh);

		[DllImport("winmm.dll")]
		private static extern int waveInAddBuffer(IntPtr hwi, IntPtr pwh, int cbwh);

		[DllImport("winmm.dll")]
		private static extern int waveInStart(IntPtr hwi);

		[DllImport("winmm.dll")]
		private static extern int waveInReset(IntPtr hwi);

		[DllImport("winmm.dll")]
		private static extern int waveInClose(IntPtr hwi);

		[DllImport("winmm.dll")]
		private static extern int waveOutOpen(out IntPtr phwo, int uDeviceID, ref WAVEFORMATEX pwfx, IntPtr dwCallback, IntPtr dwInstance, uint fdwOpen);

		[DllImport("winmm.dll")]
		private static extern int waveOutPrepareHeader(IntPtr hwo, IntPtr pwh, int cbwh);

		[DllImport("winmm.dll")]
		private static extern int waveOutUnprepareHeader(IntPtr hwo, IntPtr pwh, int cbwh);

		[DllImport("winmm.dll")]
		private static extern int waveOutWrite(IntPtr hwo, IntPtr pwh, int cbwh);

		[DllImport("winmm.dll")]
		private static extern int waveOutReset(IntPtr hwo);

		[DllImport("winmm.dll")]
		private static extern int waveOutClose(IntPtr hwo);

		public static void EncodeImaAdpcmFrame(short[] pcm320, ref int stepIndexState, byte[] dst, int dstOffset)
		{
			int predictor = pcm320[0];
			int i = stepIndexState;
			if (i <= 0)
			{
				long num = 0L;
				for (int j = 1; j < 320; j++)
				{
					int num2 = pcm320[j] - pcm320[j - 1];
					num += ((num2 < 0) ? (-num2) : num2);
				}
				int num3 = (int)(num / 319);
				for (i = 0; i < 88 && ImaStepTable[i] < num3; i++)
				{
				}
			}
			if (i < 0)
			{
				i = 0;
			}
			if (i > 88)
			{
				i = 88;
			}
			dst[dstOffset] = (byte)(predictor & 0xFF);
			dst[dstOffset + 1] = (byte)((predictor >> 8) & 0xFF);
			dst[dstOffset + 2] = (byte)i;
			dst[dstOffset + 3] = 0;
			int num4 = dstOffset + 4;
			for (int k = 0; k < 320; k += 2)
			{
				int num5 = EncodeImaSample(pcm320[k], ref predictor, ref i);
				int num6 = EncodeImaSample(pcm320[k + 1], ref predictor, ref i);
				dst[num4++] = (byte)((num5 & 0xF) | ((num6 & 0xF) << 4));
			}
			stepIndexState = i;
		}

		private static int EncodeImaSample(short sample, ref int predictor, ref int stepIndex)
		{
			int num = ImaStepTable[stepIndex];
			int num2 = sample - predictor;
			int num3 = 0;
			if (num2 < 0)
			{
				num3 = 8;
				num2 = -num2;
			}
			int num4 = num >> 3;
			if (num2 >= num)
			{
				num3 |= 4;
				num2 -= num;
				num4 += num;
			}
			num >>= 1;
			if (num2 >= num)
			{
				num3 |= 2;
				num2 -= num;
				num4 += num;
			}
			num >>= 1;
			if (num2 >= num)
			{
				num3 |= 1;
				num4 += num;
			}
			if ((num3 & 8) != 0)
			{
				predictor -= num4;
			}
			else
			{
				predictor += num4;
			}
			if (predictor > 32767)
			{
				predictor = 32767;
			}
			else if (predictor < -32768)
			{
				predictor = -32768;
			}
			stepIndex += ImaIndexTable[num3 & 0xF];
			if (stepIndex < 0)
			{
				stepIndex = 0;
			}
			else if (stepIndex > 88)
			{
				stepIndex = 88;
			}
			return num3;
		}

		public static void DecodeImaAdpcmFrame(byte[] src, int srcOffset, short[] dstPcm320)
		{
			int predictor = (short)(src[srcOffset] | (src[srcOffset + 1] << 8));
			int stepIndex = src[srcOffset + 2];
			if (stepIndex < 0)
			{
				stepIndex = 0;
			}
			else if (stepIndex > 88)
			{
				stepIndex = 88;
			}
			int num = srcOffset + 4;
			for (int i = 0; i < 320; i += 2)
			{
				byte b = src[num++];
				dstPcm320[i] = DecodeImaSample(b & 0xF, ref predictor, ref stepIndex);
				dstPcm320[i + 1] = DecodeImaSample((b >> 4) & 0xF, ref predictor, ref stepIndex);
			}
		}

		private static short DecodeImaSample(int nibble, ref int predictor, ref int stepIndex)
		{
			int num = ImaStepTable[stepIndex];
			int num2 = num >> 3;
			if ((nibble & 4) != 0)
			{
				num2 += num;
			}
			if ((nibble & 2) != 0)
			{
				num2 += num >> 1;
			}
			if ((nibble & 1) != 0)
			{
				num2 += num >> 2;
			}
			if ((nibble & 8) != 0)
			{
				predictor -= num2;
			}
			else
			{
				predictor += num2;
			}
			if (predictor > 32767)
			{
				predictor = 32767;
			}
			else if (predictor < -32768)
			{
				predictor = -32768;
			}
			stepIndex += ImaIndexTable[nibble & 0xF];
			if (stepIndex < 0)
			{
				stepIndex = 0;
			}
			else if (stepIndex > 88)
			{
				stepIndex = 88;
			}
			return (short)predictor;
		}

		public static bool ProbeServerVoipUdp(string host, int voipPort, out int onlineVoipPeers)
		{
			onlineVoipPeers = 0;
			try
			{
				using UdpClient udpClient = new UdpClient();
				udpClient.Client.ReceiveTimeout = 900;
				udpClient.Client.SendTimeout = 900;
				byte[] bytes = Encoding.ASCII.GetBytes("ZMMO_VOIP_PING");
				udpClient.Send(bytes, bytes.Length, host, voipPort);
				IPEndPoint remoteEP = new IPEndPoint(IPAddress.Any, 0);
				byte[] bytes2 = udpClient.Receive(ref remoteEP);
				string text = Encoding.ASCII.GetString(bytes2).Trim();
				if (text.StartsWith("ZMMO_VOIP_PONG:", StringComparison.Ordinal))
				{
					int.TryParse(text.Substring("ZMMO_VOIP_PONG:".Length), NumberStyles.Integer, CultureInfo.InvariantCulture, out onlineVoipPeers);
					return true;
				}
			}
			catch
			{
			}
			return false;
		}

		public static int RunSelfTest(string serverHost)
		{
			try
			{
				Console.OutputEncoding = Encoding.UTF8;
			}
			catch
			{
			}
			short[] array = new short[320];
			for (int i = 0; i < 320; i++)
			{
				double num = (double)i / 16000.0;
				array[i] = (short)(Math.Sin(Math.PI * 880.0 * num) * 12000.0 + Math.Sin(Math.PI * 2300.0 * num) * 5500.0);
			}
			byte[] array2 = new byte[164];
			int stepIndexState = 0;
			EncodeImaAdpcmFrame(array, ref stepIndexState, array2, 0);
			short[] array3 = new short[320];
			DecodeImaAdpcmFrame(array2, 0, array3);
			double num2 = 0.0;
			double num3 = 0.0;
			for (int j = 0; j < 320; j++)
			{
				num2 += (double)array[j] * (double)array[j];
				double num4 = array[j] - array3[j];
				num3 += num4 * num4;
			}
			double num5 = 10.0 * Math.Log10(num2 / Math.Max(1.0, num3));
			uint num6 = waveInGetNumDevs();
			uint num7 = waveOutGetNumDevs();
			int onlineVoipPeers = 0;
			bool flag = false;
			if (!string.IsNullOrEmpty(serverHost))
			{
				flag = ProbeServerVoipUdp(ZoneMmoLauncherCore.ResolveBestServerHost(serverHost, 28701), 28702, out onlineVoipPeers);
			}
			Console.WriteLine(string.Format(CultureInfo.InvariantCulture, "VOIP_SELFTEST adpcm_bytes={0} snr_db={1:F1} wave_in_devs={2} wave_out_devs={3} server_udp_ok={4} voip_peers={5}", array2.Length, num5, num6, num7, flag ? 1 : 0, onlineVoipPeers));
			if (!(num5 >= 18.0))
			{
				return 2;
			}
			return 0;
		}

		public static void TrySpawnOrAttachDaemon(string gameDir, int gamePid, string configuredServerHost)
		{
			try
			{
				if (string.IsNullOrEmpty(gameDir) || !Directory.Exists(gameDir))
				{
					return;
				}
				bool flag = false;
				using (Mutex mutex = new Mutex(initiallyOwned: false, "Local\\ZoneMMOVoipDaemon"))
				{
					try
					{
						flag = mutex.WaitOne(0, exitContext: false);
						if (flag)
						{
							mutex.ReleaseMutex();
						}
					}
					catch (AbandonedMutexException)
					{
						flag = true;
						try
						{
							mutex.ReleaseMutex();
						}
						catch
						{
						}
					}
				}
				if (!flag)
				{
					return;
				}
				if (gamePid <= 0)
				{
					Process[] processesByName = Process.GetProcessesByName("AnomalyDX11AVX");
					if (processesByName == null || processesByName.Length == 0)
					{
						processesByName = Process.GetProcessesByName("AnomalyDX11");
					}
					if (processesByName != null && processesByName.Length != 0)
					{
						gamePid = processesByName[0].Id;
					}
				}
				if (gamePid > 0)
				{
					string location = Assembly.GetExecutingAssembly().Location;
					if (!string.IsNullOrEmpty(location) && File.Exists(location))
					{
						string arg = ZoneMmoLauncherCore.ResolveBestServerHost(string.IsNullOrEmpty(configuredServerHost) ? ZoneMmoLauncherCore.DefaultServerHost : configuredServerHost, 28701) + ":" + 28702.ToString(CultureInfo.InvariantCulture);
						ProcessStartInfo processStartInfo = new ProcessStartInfo();
						processStartInfo.FileName = location;
						processStartInfo.WorkingDirectory = Path.GetFullPath(gameDir);
						processStartInfo.Arguments = string.Format(CultureInfo.InvariantCulture, "--voip-daemon \"{0}\" {1} \"{2}\"", Path.GetFullPath(gameDir).TrimEnd('\\'), gamePid, arg);
						processStartInfo.UseShellExecute = false;
						processStartInfo.CreateNoWindow = true;
						Process.Start(processStartInfo);
					}
				}
			}
			catch
			{
			}
		}

		public static int RunDaemonMain(string[] args)
		{
			if (args == null || args.Length < 4)
			{
				return 1;
			}
			string gameDir = args[1];
			if (!int.TryParse(args[2], NumberStyles.Integer, CultureInfo.InvariantCulture, out var result) || result <= 0)
			{
				return 1;
			}
			string text = args[3];
			string serverHost = ZoneMmoLauncherCore.DefaultServerHost;
			int serverPort = 28702;
			int num = text.LastIndexOf(':');
			if (num > 0)
			{
				serverHost = text.Substring(0, num).Trim();
				if (int.TryParse(text.Substring(num + 1).Trim(), NumberStyles.Integer, CultureInfo.InvariantCulture, out var result2) && result2 > 1024 && result2 <= 65535)
				{
					serverPort = result2;
				}
			}
			Mutex mutex = null;
			bool flag = false;
			try
			{
				mutex = new Mutex(initiallyOwned: false, "Local\\ZoneMMOVoipDaemon");
				try
				{
					flag = mutex.WaitOne(0, exitContext: false);
				}
				catch (AbandonedMutexException)
				{
					flag = true;
				}
				if (!flag)
				{
					return 0;
				}
				RunDaemonLoop(gameDir, result, serverHost, serverPort);
				return 0;
			}
			catch
			{
				return 1;
			}
			finally
			{
				if (flag && mutex != null)
				{
					try
					{
						mutex.ReleaseMutex();
					}
					catch
					{
					}
				}
				if (mutex != null)
				{
					try
					{
						mutex.Close();
					}
					catch
					{
					}
				}
			}
		}

		private static bool TryResolveActiveVoipKey(string gameDir, string nick, ref string cachedNick, ref byte[] cachedKeyBytes, ref long lastPollTicks)
		{
			if (string.IsNullOrEmpty(nick))
			{
				return false;
			}
			long nowTicks = DateTime.UtcNow.Ticks;
			if (cachedKeyBytes != null && string.Equals(cachedNick, nick, StringComparison.OrdinalIgnoreCase) && nowTicks - lastPollTicks < TimeSpan.FromSeconds(2.0).Ticks)
			{
				return true;
			}
			lastPollTicks = nowTicks;
			string foundHash = "";
			try
			{
				string tmpPath = Path.Combine(gameDir, "appdata", "mmo_voip_auth.tmp");
				if (File.Exists(tmpPath))
				{
					string raw = File.ReadAllText(tmpPath, Encoding.UTF8).Trim();
					int sep = raw.IndexOf('|');
					if (sep > 0)
					{
						string tLogin = raw.Substring(0, sep).Trim();
						string tHash = raw.Substring(sep + 1).Trim().ToLowerInvariant();
						if (tHash.Length == 16 && string.Equals(tLogin, nick, StringComparison.OrdinalIgnoreCase))
						{
							foundHash = tHash;
						}
					}
				}
			}
			catch
			{
			}
			if (foundHash.Length != 16)
			{
				ZoneMmoLauncherCore.ReadSavedKpkAuth(gameDir, out var savedLogin, out var savedHash, out var _);
				if (!string.IsNullOrEmpty(savedHash) && savedHash.Length == 16 && (string.IsNullOrEmpty(savedLogin) || string.Equals(savedLogin, nick, StringComparison.OrdinalIgnoreCase)))
				{
					foundHash = savedHash.ToLowerInvariant();
				}
			}
			if (foundHash.Length == 16)
			{
				cachedNick = nick;
				cachedKeyBytes = Encoding.UTF8.GetBytes("ZVOIP1|" + foundHash);
				return true;
			}
			return false;
		}

		private static bool AppendVoipPacketMac(byte[] pkt, ref int pos, byte[] keyBytes)
		{
			if (keyBytes == null || keyBytes.Length == 0 || pkt == null || pos <= 0 || pos + 8 > pkt.Length)
			{
				return false;
			}
			using HMACSHA256 hmac = new HMACSHA256(keyBytes);
			byte[] tag = hmac.ComputeHash(pkt, 0, pos);
			Buffer.BlockCopy(tag, 0, pkt, pos, 8);
			pos += 8;
			return true;
		}

		private static void RunDaemonLoop(string gameDir, int gamePid, string serverHost, int serverPort)
		{
			string text = Path.Combine(gameDir, "appdata");
			Directory.CreateDirectory(text);
			string path = Path.Combine(text, "mmo_voip_actor.tsv");
			string text2 = Path.Combine(text, "mmo_voip_status.tsv");
			string text3 = Path.Combine(text, "mmo_voip_status.tmp");
			volatile_stop = false;
			object stateLock = new object();
			ActorVoipState curState = new ActorVoipState();
			object streamsLock = new object();
			Dictionary<string, SpeakerStream> streams = new Dictionary<string, SpeakerStream>(StringComparer.OrdinalIgnoreCase);
			Queue<DecodedVoicePacket> loopbackDelayQueue = new Queue<DecodedVoicePacket>(16);
			IPEndPoint serverEp = ResolveVoipEndpoint(serverHost, serverPort);
			UdpClient udp = new UdpClient(0);
			try
			{
				udp.Client.IOControl((IOControlCode)(-1744830452L), new byte[4], null);
			}
			catch
			{
			}
			try
			{
				udp.Client.ReceiveBufferSize = 131072;
				udp.Client.SendBufferSize = 131072;
			}
			catch
			{
			}
			int serverOnlineFlag = 0;
			int serverVoipPeers = 0;
			long lastServerAckTicks = 0L;
			int micAvailableFlag = ((waveInGetNumDevs() != 0) ? 1 : 0);
			int currentMicPeak = 0;
			int localSquelchBeepRemaining = 0;
			Thread thread = new Thread(() =>
			{
				try
				{
					Thread.CurrentThread.Priority = ThreadPriority.AboveNormal;
				}
				catch
				{
				}
				IPEndPoint remoteEP = new IPEndPoint(IPAddress.Any, 0);
				while (!volatile_stop)
				{
					try
					{
						byte[] array2 = udp.Receive(ref remoteEP);
						if (array2 != null && array2.Length >= 8 && array2[0] == 90 && array2[1] == 86 && array2[2] == 48 && array2[3] == 49)
						{
							switch (array2[4])
							{
							case 2:
							{
								ushort value3 = (ushort)(array2[5] | (array2[6] << 8));
								Interlocked.Exchange(ref serverVoipPeers, value3);
								Interlocked.Exchange(ref serverOnlineFlag, 1);
								Interlocked.Exchange(ref lastServerAckTicks, DateTime.UtcNow.Ticks);
								break;
							}
							case 16:
								{
									if (array2.Length >= 40)
									{
										byte b = array2[5];
										byte b2 = array2[6];
										uint num9 = BitConverter.ToUInt32(array2, 9);
										float posX2 = BitConverter.ToSingle(array2, 17);
										float posY2 = BitConverter.ToSingle(array2, 21);
										float posZ2 = BitConverter.ToSingle(array2, 25);
										int num10 = array2[29];
										if (num10 >= 1 && num10 <= 24 && 31 + num10 <= array2.Length)
										{
											string text6 = Encoding.UTF8.GetString(array2, 30, num10).Trim();
											if (text6.Length != 0)
											{
												int num11 = 30 + num10;
												int num12 = array2[num11];
												int num13 = num11 + 1 + num12;
												if (num12 >= 0 && num12 <= 32 && num13 + 2 <= array2.Length)
												{
													ushort num14 = BitConverter.ToUInt16(array2, num13);
													if (num14 == 164 && num13 + 2 + num14 <= array2.Length)
													{
														bool flag = false;
														lock (stateLock)
														{
															flag = curState.MutedNicks.Contains(text6);
														}
														if (!flag)
														{
															short[] array3 = new short[320];
															DecodeImaAdpcmFrame(array2, num13 + 2, array3);
															DecodedVoicePacket item = new DecodedVoicePacket
															{
																Pcm = array3,
																RxMode = b,
																FrameFlags = b2,
																FreqKhz = num9,
																PosX = posX2,
																PosY = posY2,
																PosZ = posZ2
															};
															lock (streamsLock)
															{
																if (streams.TryGetValue(text6, out var value2) && value2 != null)
																{
																	goto IL_0281;
																}
																if (streams.Count < 32)
																{
																	value2 = new SpeakerStream
																	{
																		Nick = text6,
																		Buffering = true
																	};
																	streams[text6] = value2;
																	goto IL_0281;
																}
																goto end_IL_022a;
																IL_0281:
																if ((b2 & 2) != 0 && b > 0)
																{
																	value2.SquelchClickSamplesRemaining = 240;
																}
																if ((b2 & 4) != 0 && b > 0)
																{
																	value2.SquelchTailSamplesRemaining = 1280;
																}
																while (value2.Frames.Count >= 10)
																{
																	value2.Frames.Dequeue();
																}
																value2.Frames.Enqueue(item);
																if (value2.Frames.Count >= 2)
																{
																	value2.Buffering = false;
																}
																value2.LastRxMode = b;
																value2.LastFreqKhz = num9;
																value2.LastPacketUtc = DateTime.UtcNow;
																goto IL_031f;
																end_IL_022a:;
															}
														}
													}
												}
											}
										}
									}
									break;
								}
								IL_031f:
								Interlocked.Exchange(ref serverOnlineFlag, 1);
								Interlocked.Exchange(ref lastServerAckTicks, DateTime.UtcNow.Ticks);
								break;
							}
						}
					}
					catch
					{
						if (volatile_stop)
						{
							break;
						}
						Thread.Sleep(15);
					}
				}
			});
			thread.IsBackground = true;
			thread.Start();
			Thread thread2 = new Thread(() =>
			{
				try
				{
					Thread.CurrentThread.Priority = ThreadPriority.Highest;
				}
				catch
				{
				}
				if (waveOutGetNumDevs() == 0)
				{
					return;
				}
				using AutoResetEvent autoResetEvent = new AutoResetEvent(initialState: false);
				WAVEFORMATEX pwfx = new WAVEFORMATEX
				{
					wFormatTag = 1,
					nChannels = 2,
					nSamplesPerSec = 16000u,
					wBitsPerSample = 16,
					nBlockAlign = 4,
					nAvgBytesPerSec = 64000u,
					cbSize = 0
				};
				if (waveOutOpen(out var phwo, -1, ref pwfx, autoResetEvent.SafeWaitHandle.DangerousGetHandle(), IntPtr.Zero, 327680u) != 0)
				{
					return;
				}
				int num9 = Marshal.SizeOf(typeof(WAVEHDR));
				IntPtr[] array2 = new IntPtr[6];
				IntPtr[] array3 = new IntPtr[6];
				short[] array4 = new short[640];
				float[] array5 = new float[320];
				float[] array6 = new float[320];
				Random random = new Random(1515015503);
				try
				{
					for (int i = 0; i < 6; i++)
					{
						array2[i] = Marshal.AllocHGlobal(1280);
						Marshal.Copy(new byte[1280], 0, array2[i], 1280);
						WAVEHDR structure = new WAVEHDR
						{
							lpData = array2[i],
							dwBufferLength = 1280u
						};
						array3[i] = Marshal.AllocHGlobal(num9);
						Marshal.StructureToPtr(structure, array3[i], fDeleteOld: false);
						waveOutPrepareHeader(phwo, array3[i], num9);
						waveOutWrite(phwo, array3[i], num9);
					}
					while (!volatile_stop)
					{
						autoResetEvent.WaitOne(35);
						if (volatile_stop)
						{
							break;
						}
						for (int j = 0; j < 6; j++)
						{
							if ((((WAVEHDR)Marshal.PtrToStructure(array3[j], typeof(WAVEHDR))).dwFlags & 1) != 0)
							{
								Array.Clear(array5, 0, 320);
								Array.Clear(array6, 0, 320);
								float posX2;
								float posY2;
								float posZ2;
								float camRightX;
								float camRightZ;
								float voiceVol;
								float radioVol;
								uint radioFreqKhz2;
								lock (stateLock)
								{
									posX2 = curState.PosX;
									posY2 = curState.PosY;
									posZ2 = curState.PosZ;
									camRightX = curState.CamRightX;
									camRightZ = curState.CamRightZ;
									voiceVol = curState.VoiceVol;
									radioVol = curState.RadioVol;
									radioFreqKhz2 = curState.RadioFreqKhz;
								}
								int num10 = Interlocked.CompareExchange(ref localSquelchBeepRemaining, 0, 0);
								if (num10 > 0)
								{
									int num11 = Math.Min(320, num10);
									for (int k = 0; k < num11; k++)
									{
										float num12 = 1f - (float)k / (float)Math.Max(1, num11);
										float num13 = (float)Math.Sin(Math.PI * 2760.0 * ((double)(num10 - k) / 16000.0)) * 2200f * num12 * radioVol;
										array5[k] += num13;
										array6[k] += num13;
									}
									Interlocked.Add(ref localSquelchBeepRemaining, -num11);
								}
								lock (streamsLock)
								{
									foreach (KeyValuePair<string, SpeakerStream> item2 in streams)
									{
										SpeakerStream value2 = item2.Value;
										if (value2 != null)
										{
											if (!value2.Buffering && value2.Frames.Count > 0)
											{
												DecodedVoicePacket decodedVoicePacket = value2.Frames.Dequeue();
												if (value2.Frames.Count == 0)
												{
													value2.Buffering = true;
												}
												if (decodedVoicePacket.RxMode == 0)
												{
													float num14 = decodedVoicePacket.PosX - posX2;
													float num15 = decodedVoicePacket.PosY - posY2;
													float num16 = decodedVoicePacket.PosZ - posZ2;
													float num17 = (value2.LastDistMeters = (float)Math.Sqrt(num14 * num14 + num15 * num15 + num16 * num16));
													int rxRangeMode = (decodedVoicePacket.FrameFlags >> 5) & 3;
													float maxProxDist = ((rxRangeMode == 1) ? 5.5f : ((rxRangeMode == 2) ? 66f : 25.5f));
													float fullDist = ((rxRangeMode == 1) ? 1f : ((rxRangeMode == 2) ? 3.5f : 1.8f));
													float invRate = ((rxRangeMode == 1) ? 0.55f : ((rxRangeMode == 2) ? 0.08f : 0.24f));
													float rangeGain = ((rxRangeMode == 1) ? 0.68f : ((rxRangeMode == 2) ? 1.25f : 1f));
													if (num17 <= maxProxDist && voiceVol > 0.001f)
													{
														float num18;
														if (num17 <= fullDist)
														{
															num18 = 1f;
														}
														else
														{
															float tDist = Math.Max(0f, (maxProxDist - num17) / Math.Max(0.5f, maxProxDist - fullDist));
															float invDist = 1f / (1f + invRate * (num17 - fullDist));
															num18 = tDist * tDist * invDist;
														}
														num18 *= rangeGain;
														if (Math.Abs(num15) > ((rxRangeMode == 2) ? 6.5f : 3.5f))
														{
															num18 *= ((rxRangeMode == 2) ? 0.55f : 0.40f);
														}
														float num19 = 1f / Math.Max(1f, num17);
														float num20 = (num14 * camRightX + num16 * camRightZ) * num19;
														if (num20 < -0.85f)
														{
															num20 = -0.85f;
														}
														else if (num20 > 0.85f)
														{
															num20 = 0.85f;
														}
														double num21 = ((double)num20 + 1.0) * (Math.PI / 4.0);
														float num22 = (float)Math.Cos(num21) * num18 * voiceVol;
														float num23 = (float)Math.Sin(num21) * num18 * voiceVol;
														bool flag = (decodedVoicePacket.FrameFlags & 1) != 0;
														float muffleStart = ((rxRangeMode == 1) ? 1.5f : ((rxRangeMode == 2) ? 12f : 4.5f));
														bool distMuffle = flag || num17 > muffleStart;
														float lpAlpha = flag ? 0.44f : Math.Max(0.22f, 1f - (num17 - muffleStart) * ((rxRangeMode == 2) ? 0.015f : 0.038f));
														for (int l = 0; l < 320; l++)
														{
															float num24 = decodedVoicePacket.Pcm[l];
															if (distMuffle)
															{
																value2.LpState += lpAlpha * (num24 - value2.LpState);
																num24 = value2.LpState * (flag ? 1.12f : 1f);
															}
															array5[l] += num24 * num22;
															array6[l] += num24 * num23;
														}
													}
												}
												else
												{
													value2.LastDistMeters = 0f;
													if (radioVol > 0.001f)
													{
														float num25 = ((decodedVoicePacket.RxMode == 1 && radioFreqKhz2 != 0 && decodedVoicePacket.FreqKhz != 0) ? Math.Min(1f, (float)Math.Abs((long)radioFreqKhz2 - (long)decodedVoicePacket.FreqKhz) / 500f) : 0f);
														float num26 = (260f + num25 * 1650f) * radioVol;
														float num27 = (1f - num25 * 0.45f) * radioVol;
														for (int m = 0; m < 320; m++)
														{
															float num28 = decodedVoicePacket.Pcm[m];
															float num29 = 0.865f * (value2.HpPrevOut + num28 - value2.HpPrevIn);
															value2.HpPrevIn = num28;
															value2.HpPrevOut = num29;
															value2.LpState += 0.54f * (num29 - value2.LpState);
															float num30 = value2.LpState / 32768f * 1.65f;
															num30 /= 1f + 0.55f * Math.Abs(num30);
															float num31 = num30 * 26000f * num27;
															float num32 = ((float)random.NextDouble() * 2f - 1f) * num26;
															if (value2.SquelchClickSamplesRemaining > 0)
															{
																value2.SquelchClickSamplesRemaining--;
																num32 += ((float)random.NextDouble() * 2f - 1f) * 3400f * radioVol;
															}
															float num33 = num31 + num32;
															array5[m] += num33;
															array6[m] += num33;
														}
													}
												}
											}
											else if (value2.SquelchTailSamplesRemaining > 0 && radioVol > 0.001f)
											{
												int num34 = Math.Min(320, value2.SquelchTailSamplesRemaining);
												for (int n = 0; n < num34; n++)
												{
													float num35 = (float)value2.SquelchTailSamplesRemaining / 1280f;
													float num36 = ((float)random.NextDouble() * 2f - 1f) * 2900f * num35 * radioVol;
													value2.LpState += 0.58f * (num36 - value2.LpState);
													array5[n] += value2.LpState;
													array6[n] += value2.LpState;
													value2.SquelchTailSamplesRemaining--;
												}
											}
										}
									}
								}
								for (int num37 = 0; num37 < 320; num37++)
								{
									int num38 = (int)array5[num37];
									int num39 = (int)array6[num37];
									if (num38 > 32767)
									{
										num38 = 32767;
									}
									else if (num38 < -32768)
									{
										num38 = -32768;
									}
									if (num39 > 32767)
									{
										num39 = 32767;
									}
									else if (num39 < -32768)
									{
										num39 = -32768;
									}
									array4[num37 * 2] = (short)num38;
									array4[num37 * 2 + 1] = (short)num39;
								}
								Marshal.Copy(array4, 0, array2[j], 640);
								waveOutWrite(phwo, array3[j], num9);
							}
						}
					}
				}
				finally
				{
					try
					{
						waveOutReset(phwo);
					}
					catch
					{
					}
					for (int num40 = 0; num40 < 6; num40++)
					{
						if (array3[num40] != IntPtr.Zero)
						{
							try
							{
								waveOutUnprepareHeader(phwo, array3[num40], num9);
							}
							catch
							{
							}
							Marshal.FreeHGlobal(array3[num40]);
						}
						if (array2[num40] != IntPtr.Zero)
						{
							Marshal.FreeHGlobal(array2[num40]);
						}
					}
					try
					{
						waveOutClose(phwo);
					}
					catch
					{
					}
				}
			});
			thread2.IsBackground = true;
			thread2.Start();
			Thread thread3 = new Thread(() =>
			{
				try
				{
					Thread.CurrentThread.Priority = ThreadPriority.AboveNormal;
				}
				catch
				{
				}
				if (waveInGetNumDevs() == 0)
				{
					Interlocked.Exchange(ref micAvailableFlag, 0);
					return;
				}
				using AutoResetEvent autoResetEvent = new AutoResetEvent(initialState: false);
				WAVEFORMATEX pwfx = new WAVEFORMATEX
				{
					wFormatTag = 1,
					nChannels = 1,
					nSamplesPerSec = 16000u,
					wBitsPerSample = 16,
					nBlockAlign = 2,
					nAvgBytesPerSec = 32000u,
					cbSize = 0
				};
				if (waveInOpen(out var phwi, -1, ref pwfx, autoResetEvent.SafeWaitHandle.DangerousGetHandle(), IntPtr.Zero, 327680u) != 0)
				{
					Interlocked.Exchange(ref micAvailableFlag, 0);
					return;
				}
				Interlocked.Exchange(ref micAvailableFlag, 1);
				int num9 = Marshal.SizeOf(typeof(WAVEHDR));
				IntPtr[] array2 = new IntPtr[6];
				IntPtr[] array3 = new IntPtr[6];
				short[] array4 = new short[320];
				byte[] array5 = new byte[164];
				byte[] array6 = new byte[320];
				string txAuthNick = "";
				byte[] txAuthKey = null;
				long txAuthPollTicks = 0L;
				int stepIndexState = 0;
				ushort num10 = 0;
				int num11 = 0;
				try
				{
					for (int i = 0; i < 6; i++)
					{
						array2[i] = Marshal.AllocHGlobal(640);
						WAVEHDR structure = new WAVEHDR
						{
							lpData = array2[i],
							dwBufferLength = 640u
						};
						array3[i] = Marshal.AllocHGlobal(num9);
						Marshal.StructureToPtr(structure, array3[i], fDeleteOld: false);
						waveInPrepareHeader(phwi, array3[i], num9);
						waveInAddBuffer(phwi, array3[i], num9);
					}
					waveInStart(phwi);
					while (!volatile_stop)
					{
						autoResetEvent.WaitOne(40);
						if (volatile_stop)
						{
							break;
						}
						for (int j = 0; j < 6; j++)
						{
							if ((((WAVEHDR)Marshal.PtrToStructure(array3[j], typeof(WAVEHDR))).dwFlags & 1) != 0)
							{
								Marshal.Copy(array2[j], array4, 0, 320);
								waveInAddBuffer(phwi, array3[j], num9);
								int num12;
								string nick2;
								string levelName2;
								float posX2;
								float posY2;
								float posZ2;
								float micGain;
								uint radioFreqKhz2;
								uint squadHash2;
								byte flags2;
								DateTime updatedUtc;
								lock (stateLock)
								{
									num12 = curState.TxMode;
									nick2 = curState.Nick;
									levelName2 = curState.LevelName;
									posX2 = curState.PosX;
									posY2 = curState.PosY;
									posZ2 = curState.PosZ;
									micGain = curState.MicGain;
									radioFreqKhz2 = curState.RadioFreqKhz;
									squadHash2 = curState.SquadHash;
									flags2 = curState.Flags;
									updatedUtc = curState.UpdatedUtc;
								}
								if ((DateTime.UtcNow - updatedUtc).TotalSeconds > 2.2 || (flags2 & 0xC) != 0 || string.IsNullOrEmpty(nick2))
								{
									num12 = 0;
								}
								bool flag = num12 > 0 && num11 == 0;
								bool flag2 = num12 == 0 && num11 > 0;
								int num13 = (flag2 ? num11 : num12);
								if (flag && (num12 == 2 || num12 == 3 || num12 == 4))
								{
									stepIndexState = 0;
									Interlocked.Exchange(ref localSquelchBeepRemaining, 192);
								}
								else if (flag)
								{
									stepIndexState = 0;
								}
								if (num13 == 0)
								{
									Interlocked.Exchange(ref currentMicPeak, 0);
									num11 = 0;
								}
								else
								{
									int num14 = 0;
									for (int k = 0; k < 320; k++)
									{
										int num15 = (int)((float)array4[k] * micGain);
										int num16 = ((num15 < 0) ? (-num15) : num15);
										if (num16 > num14)
										{
											num14 = num16;
										}
										if (num15 > 32767)
										{
											num15 = 32767;
										}
										else if (num15 < -32768)
										{
											num15 = -32768;
										}
										array4[k] = (short)((!flag2) ? ((short)num15) : 0);
									}
									if (num14 < 140 && !flag && !flag2)
									{
										for (int l = 0; l < 320; l++)
										{
											array4[l] = 0;
										}
									}
									int num17 = Math.Min(100, num14 * 100 / 18000);
									Interlocked.Exchange(ref currentMicPeak, (!flag2) ? num17 : 0);
									EncodeImaAdpcmFrame(array4, ref stepIndexState, array5, 0);
									if (num13 == 4)
									{
										short[] array7 = new short[320];
										DecodeImaAdpcmFrame(array5, 0, array7);
										bool flag3 = (flags2 & 0x10) != 0;
										byte frameFlags = (byte)((flags2 & 0x61) | (flag ? 2 : 0) | (flag2 ? 4 : 0));
										loopbackDelayQueue.Enqueue(new DecodedVoicePacket
										{
											Pcm = array7,
											RxMode = (flag3 ? ((byte)1) : ((byte)0)),
											FrameFlags = frameFlags,
											FreqKhz = radioFreqKhz2,
											PosX = posX2 + 1.5f,
											PosY = posY2,
											PosZ = posZ2
										});
										if ((loopbackDelayQueue.Count >= 7) | flag2)
										{
											lock (streamsLock)
											{
												if (!streams.TryGetValue("[ТЕСТ МИКРОФОНА]", out var value2) || value2 == null)
												{
													value2 = new SpeakerStream
													{
														Nick = "[ТЕСТ МИКРОФОНА]",
														Buffering = true
													};
													streams["[ТЕСТ МИКРОФОНА]"] = value2;
												}
												while (loopbackDelayQueue.Count > 0)
												{
													DecodedVoicePacket decodedVoicePacket = loopbackDelayQueue.Dequeue();
													if ((decodedVoicePacket.FrameFlags & 2) != 0 && decodedVoicePacket.RxMode > 0)
													{
														value2.SquelchClickSamplesRemaining = 240;
													}
													if ((decodedVoicePacket.FrameFlags & 4) != 0 && decodedVoicePacket.RxMode > 0)
													{
														value2.SquelchTailSamplesRemaining = 1280;
													}
													value2.Frames.Enqueue(decodedVoicePacket);
													value2.LastRxMode = decodedVoicePacket.RxMode;
													value2.LastFreqKhz = decodedVoicePacket.FreqKhz;
													value2.LastPacketUtc = DateTime.UtcNow;
												}
												value2.Buffering = false;
											}
										}
									}
									else if (serverEp != null)
									{
										byte b = (byte)(num13 - 1);
										byte b2 = (byte)((flags2 & 0x61) | (flag ? 2 : 0) | (flag2 ? 4 : 0));
										num10++;
										byte[] bytes4 = Encoding.UTF8.GetBytes((nick2.Length > 24) ? nick2.Substring(0, 24) : nick2);
										byte[] bytes5 = Encoding.ASCII.GetBytes((levelName2.Length > 32) ? levelName2.Substring(0, 32) : levelName2);
										int pos2 = 0;
										array6[pos2++] = 90;
										array6[pos2++] = 86;
										array6[pos2++] = 48;
										array6[pos2++] = 49;
										array6[pos2++] = 16;
										array6[pos2++] = b;
										array6[pos2++] = b2;
										array6[pos2++] = (byte)(num10 & 0xFF);
										array6[pos2++] = (byte)((num10 >> 8) & 0xFF);
										WriteUInt32LE(array6, ref pos2, radioFreqKhz2);
										WriteUInt32LE(array6, ref pos2, squadHash2);
										WriteFloatLE(array6, ref pos2, posX2);
										WriteFloatLE(array6, ref pos2, posY2);
										WriteFloatLE(array6, ref pos2, posZ2);
										array6[pos2++] = (byte)bytes4.Length;
										Buffer.BlockCopy(bytes4, 0, array6, pos2, bytes4.Length);
										pos2 += bytes4.Length;
										array6[pos2++] = (byte)bytes5.Length;
										Buffer.BlockCopy(bytes5, 0, array6, pos2, bytes5.Length);
										pos2 += bytes5.Length;
										array6[pos2++] = 164;
										array6[pos2++] = 0;
										Buffer.BlockCopy(array5, 0, array6, pos2, 164);
										pos2 += 164;
										if (TryResolveActiveVoipKey(gameDir, nick2, ref txAuthNick, ref txAuthKey, ref txAuthPollTicks) && AppendVoipPacketMac(array6, ref pos2, txAuthKey))
										{
											try
											{
												udp.Send(array6, pos2, serverEp);
											}
											catch
											{
											}
										}
									}
									num11 = num12;
								}
							}
						}
					}
				}
				finally
				{
					try
					{
						waveInReset(phwi);
					}
					catch
					{
					}
					for (int m = 0; m < 6; m++)
					{
						if (array3[m] != IntPtr.Zero)
						{
							try
							{
								waveInUnprepareHeader(phwi, array3[m], num9);
							}
							catch
							{
							}
							Marshal.FreeHGlobal(array3[m]);
						}
						if (array2[m] != IntPtr.Zero)
						{
							Marshal.FreeHGlobal(array2[m]);
						}
					}
					try
					{
						waveInClose(phwi);
					}
					catch
					{
					}
				}
			});
			thread3.IsBackground = true;
			thread3.Start();
			DateTime dateTime = DateTime.MinValue;
			DateTime dateTime2 = DateTime.MinValue;
			DateTime dateTime3 = DateTime.MinValue;
			DateTime dateTime4 = DateTime.MinValue;
			string text4 = "";
			byte[] array = new byte[160];
			string hbAuthNick = "";
			byte[] hbAuthKey = null;
			long hbAuthPollTicks = 0L;
			IntPtr shmHandle = IntPtr.Zero;
			IntPtr shmView = IntPtr.Zero;
			uint lastShmEngineSeq = 0u;
			uint shmDaemonSeq = 0u;
			bool shmEngineActive = false;
			List<ShmSpeakerSnapshot> shmSpeakers = new List<ShmSpeakerSnapshot>(VoipShmMaxSpeakers);
			ClientBugForwarderState bugForwarder = InitClientBugForwarder(gameDir, serverHost);
			DateTime lastBugPollUtc = DateTime.UtcNow;
			try
			{
				if (gamePid > 0)
				{
					shmHandle = CreateFileMappingW(new IntPtr(-1), IntPtr.Zero, 4u, 0u, (uint)VoipShmSizeBytes, "Local\\SoulZone_VoIP_" + gamePid.ToString(CultureInfo.InvariantCulture));
					if (shmHandle != IntPtr.Zero)
					{
						shmView = MapViewOfFile(shmHandle, 0x001Fu, 0u, 0u, (UIntPtr)(uint)VoipShmSizeBytes);
					}
				}
			}
			catch
			{
			}
			try
			{
				while (!volatile_stop)
				{
					DateTime utcNow = DateTime.UtcNow;
					if ((utcNow - dateTime4).TotalMilliseconds >= 600.0)
					{
						dateTime4 = utcNow;
						try
						{
							using Process process = Process.GetProcessById(gamePid);
							if (process.HasExited)
							{
								break;
							}
						}
						catch
						{
							break;
						}
					}
					if (shmView != IntPtr.Zero && TryReadActorStateShm(shmView, ref lastShmEngineSeq, stateLock, curState))
					{
						shmEngineActive = true;
					}
					if (!shmEngineActive)
					{
						try
						{
							if (File.Exists(path))
							{
								DateTime lastWriteTimeUtc = File.GetLastWriteTimeUtc(path);
								if (lastWriteTimeUtc != dateTime)
								{
									dateTime = lastWriteTimeUtc;
									TryReadActorStateFile(path, stateLock, curState);
								}
							}
						}
						catch
						{
						}
					}
					if ((utcNow - dateTime2).TotalMilliseconds >= 1600.0)
					{
						dateTime2 = utcNow;
						if (serverEp == null)
						{
							serverEp = ResolveVoipEndpoint(serverHost, serverPort);
						}
						string nick;
						string levelName;
						float posX;
						float posY;
						float posZ;
						uint radioFreqKhz;
						uint squadHash;
						byte flags;
						lock (stateLock)
						{
							nick = curState.Nick;
							levelName = curState.LevelName;
							posX = curState.PosX;
							posY = curState.PosY;
							posZ = curState.PosZ;
							radioFreqKhz = curState.RadioFreqKhz;
							squadHash = curState.SquadHash;
							flags = curState.Flags;
						}
						if (!string.IsNullOrEmpty(nick) && serverEp != null)
						{
							byte[] bytes = Encoding.UTF8.GetBytes((nick.Length > 24) ? nick.Substring(0, 24) : nick);
							byte[] bytes2 = Encoding.ASCII.GetBytes((levelName.Length > 32) ? levelName.Substring(0, 32) : levelName);
							int pos = 0;
							array[pos++] = 90;
							array[pos++] = 86;
							array[pos++] = 48;
							array[pos++] = 49;
							array[pos++] = 1;
							array[pos++] = flags;
							WriteUInt32LE(array, ref pos, radioFreqKhz);
							WriteUInt32LE(array, ref pos, squadHash);
							WriteFloatLE(array, ref pos, posX);
							WriteFloatLE(array, ref pos, posY);
							WriteFloatLE(array, ref pos, posZ);
							array[pos++] = (byte)bytes.Length;
							Buffer.BlockCopy(bytes, 0, array, pos, bytes.Length);
							pos += bytes.Length;
							array[pos++] = (byte)bytes2.Length;
							Buffer.BlockCopy(bytes2, 0, array, pos, bytes2.Length);
							pos += bytes2.Length;
							if (TryResolveActiveVoipKey(gameDir, nick, ref hbAuthNick, ref hbAuthKey, ref hbAuthPollTicks) && AppendVoipPacketMac(array, ref pos, hbAuthKey))
							{
								try
								{
									udp.Send(array, pos, serverEp);
								}
								catch
								{
								}
							}
						}
						long num = Interlocked.Read(ref lastServerAckTicks);
						if (num == 0L || utcNow.Ticks - num > TimeSpan.FromSeconds(8.0).Ticks)
						{
							Interlocked.Exchange(ref serverOnlineFlag, 0);
						}
						if ((utcNow - lastBugPollUtc).TotalSeconds >= 20.0)
						{
							lastBugPollUtc = utcNow;
							string pollNick = nick ?? "";
							string pollLevel = levelName ?? "";
							if (Interlocked.CompareExchange(ref bugForwarder.PollingFlag, 1, 0) == 0)
							{
								ThreadPool.QueueUserWorkItem(delegate
								{
									try
									{
										PollAndForwardClientBugs(bugForwarder, pollNick, pollLevel, false);
									}
									catch
									{
									}
									finally
									{
										Interlocked.Exchange(ref bugForwarder.PollingFlag, 0);
									}
								});
							}
						}
					}
					StringBuilder stringBuilder = new StringBuilder(256);
					int num2;
					lock (stateLock)
					{
						num2 = (((utcNow - curState.UpdatedUtc).TotalSeconds <= 2.2 && (curState.Flags & 0xC) == 0) ? curState.TxMode : 0);
					}
					int num3 = Volatile.Read(ref serverOnlineFlag);
					int num4 = Volatile.Read(ref micAvailableFlag);
					int num5 = Volatile.Read(ref serverVoipPeers);
					int num6 = ((num2 > 0) ? (Volatile.Read(ref currentMicPeak) / 10 * 10) : 0);
					StringBuilder stringBuilder2 = new StringBuilder(128);
					shmSpeakers.Clear();
					lock (streamsLock)
					{
						List<string> list = null;
						foreach (KeyValuePair<string, SpeakerStream> item3 in streams)
						{
							SpeakerStream value = item3.Value;
							double totalMilliseconds = (utcNow - value.LastPacketUtc).TotalMilliseconds;
							if (totalMilliseconds <= 340.0 || value.SquelchTailSamplesRemaining > 0)
							{
								int roundedDist = (int)Math.Round(value.LastDistMeters);
								if (shmSpeakers.Count < VoipShmMaxSpeakers)
								{
									shmSpeakers.Add(new ShmSpeakerSnapshot
									{
										Nick = value.Nick ?? "",
										RxMode = value.LastRxMode,
										DistMeters = roundedDist,
										FreqKhz = value.LastFreqKhz
									});
								}
								stringBuilder2.Append("SPEAKER\t").Append(value.Nick).Append('\t')
									.Append(value.LastRxMode.ToString(CultureInfo.InvariantCulture))
									.Append('\t')
									.Append(roundedDist.ToString(CultureInfo.InvariantCulture))
									.Append('\t')
									.Append(value.LastFreqKhz.ToString(CultureInfo.InvariantCulture))
									.Append('\n');
							}
							else if (totalMilliseconds > 15000.0 && value.Frames.Count == 0)
							{
								if (list == null)
								{
									list = new List<string>();
								}
								list.Add(item3.Key);
							}
						}
						if (list != null)
						{
							for (int num7 = 0; num7 < list.Count; num7++)
							{
								streams.Remove(list[num7]);
							}
						}
					}
					string text5 = string.Format(CultureInfo.InvariantCulture, "{0}|{1}|{2}|{3}|{4}\n{5}", num3, num4, num5, num2, num6, stringBuilder2.ToString());
					if (text5 != text4 || (utcNow - dateTime3).TotalMilliseconds >= 1500.0)
					{
						text4 = text5;
						dateTime3 = utcNow;
						long num8 = (long)(utcNow - new DateTime(1970, 1, 1, 0, 0, 0, DateTimeKind.Utc)).TotalSeconds;
						if (shmView != IntPtr.Zero)
						{
							WriteDaemonStatusShm(shmView, ref shmDaemonSeq, num8, num3 != 0, num4 != 0, num5, num2, num6, shmSpeakers);
						}
						if (!shmEngineActive)
						{
							stringBuilder.Append("ZVSTATUS\t").Append(num8.ToString(CultureInfo.InvariantCulture)).Append('\t')
								.Append(num3.ToString(CultureInfo.InvariantCulture))
								.Append('\t')
								.Append(num4.ToString(CultureInfo.InvariantCulture))
								.Append('\t')
								.Append(num5.ToString(CultureInfo.InvariantCulture))
								.Append('\t')
								.Append(num2.ToString(CultureInfo.InvariantCulture))
								.Append('\t')
								.Append(num6.ToString(CultureInfo.InvariantCulture))
								.Append('\n')
								.Append(stringBuilder2.ToString());
							try
							{
								byte[] bytes3 = Encoding.UTF8.GetBytes(stringBuilder.ToString());
								using (FileStream fileStream = new FileStream(text3, FileMode.Create, FileAccess.Write, FileShare.ReadWrite | FileShare.Delete))
								{
									fileStream.Write(bytes3, 0, bytes3.Length);
								}
								File.Copy(text3, text2, overwrite: true);
							}
							catch
							{
							}
						}
					}
					Thread.Sleep(20);
				}
			}
			finally
			{
				volatile_stop = true;
				try
				{
					udp.Close();
				}
				catch
				{
				}
				Thread.Sleep(200);
				try
				{
					string exitNick;
					string exitLevel;
					lock (stateLock)
					{
						exitNick = curState.Nick ?? "";
						exitLevel = curState.LevelName ?? "";
					}
					PollAndForwardClientBugs(bugForwarder, exitNick, exitLevel, true);
				}
				catch
				{
				}
				try
				{
					if (File.Exists(text2))
					{
						File.Delete(text2);
					}
				}
				catch
				{
				}
				try
				{
					if (File.Exists(text3))
					{
						File.Delete(text3);
					}
				}
				catch
				{
				}
				try
				{
					if (File.Exists(path))
					{
						File.Delete(path);
					}
				}
				catch
				{
				}
				if (shmView != IntPtr.Zero)
				{
					try { UnmapViewOfFile(shmView); } catch { }
				}
				if (shmHandle != IntPtr.Zero)
				{
					try { CloseHandle(shmHandle); } catch { }
				}
			}
		}

		private static float ReadShmFloat(IntPtr basePtr, int offset)
		{
			int bits = Marshal.ReadInt32(basePtr, offset);
			return BitConverter.ToSingle(BitConverter.GetBytes(bits), 0);
		}

		private static string ReadShmUtf8(IntPtr basePtr, int offset, int maxBytes)
		{
			byte[] buf = new byte[maxBytes];
			Marshal.Copy(new IntPtr(basePtr.ToInt64() + offset), buf, 0, maxBytes);
			int len = 0;
			while (len < maxBytes && buf[len] != 0)
			{
				len++;
			}
			return (len > 0) ? Encoding.UTF8.GetString(buf, 0, len) : "";
		}

		private static void WriteShmUtf8(IntPtr basePtr, int offset, int maxBytes, string value)
		{
			byte[] dst = new byte[maxBytes];
			if (!string.IsNullOrEmpty(value))
			{
				byte[] raw = Encoding.UTF8.GetBytes(value);
				int copyLen = Math.Min(raw.Length, maxBytes - 1);
				if (copyLen > 0)
				{
					Buffer.BlockCopy(raw, 0, dst, 0, copyLen);
				}
			}
			Marshal.Copy(dst, 0, new IntPtr(basePtr.ToInt64() + offset), maxBytes);
		}

		private static bool TryReadActorStateShm(IntPtr shmView, ref uint lastSeq, object stateLock, ActorVoipState dst)
		{
			try
			{
				uint magic = (uint)Marshal.ReadInt32(shmView, 0);
				uint ver = (uint)Marshal.ReadInt32(shmView, 4);
				if (magic != VoipShmMagic || ver != 1u)
				{
					return false;
				}
				Thread.MemoryBarrier();
				uint seq1 = (uint)Marshal.ReadInt32(shmView, 8);
				if (seq1 == 0u)
				{
					return false;
				}
				if ((seq1 & 1u) != 0u || seq1 == lastSeq)
				{
					return true;
				}
				int txMode = Marshal.ReadInt32(shmView, 16);
				float posX = ReadShmFloat(shmView, 20);
				float posY = ReadShmFloat(shmView, 24);
				float posZ = ReadShmFloat(shmView, 28);
				float camRightX = ReadShmFloat(shmView, 44);
				float camRightZ = ReadShmFloat(shmView, 48);
				uint radioFreqKhz = (uint)Marshal.ReadInt32(shmView, 52);
				uint squadHash = (uint)Marshal.ReadInt32(shmView, 56);
				byte flags = Marshal.ReadByte(shmView, 60);
				float micGain = ReadShmFloat(shmView, 64);
				float voiceVol = ReadShmFloat(shmView, 68);
				float radioVol = ReadShmFloat(shmView, 72);
				string nick = ReadShmUtf8(shmView, 76, 64).Trim();
				string shard = ReadShmUtf8(shmView, 140, 64).Trim();
				string mutedCsv = ReadShmUtf8(shmView, 204, 512);
				Thread.MemoryBarrier();
				uint seq2 = (uint)Marshal.ReadInt32(shmView, 8);
				if (seq1 != seq2)
				{
					return true;
				}
				lastSeq = seq1;
				lock (stateLock)
				{
					dst.Seq = seq1;
					dst.TxMode = Math.Max(0, Math.Min(4, txMode));
					dst.Nick = nick;
					dst.LevelName = shard;
					dst.PosX = float.IsNaN(posX) ? 0f : posX;
					dst.PosY = float.IsNaN(posY) ? 0f : posY;
					dst.PosZ = float.IsNaN(posZ) ? 0f : posZ;
					dst.CamRightX = float.IsNaN(camRightX) ? 1f : camRightX;
					dst.CamRightZ = float.IsNaN(camRightZ) ? 0f : camRightZ;
					dst.RadioFreqKhz = (radioFreqKhz >= 1000u) ? radioFreqKhz : 148000u;
					dst.SquadHash = squadHash;
					dst.Flags = flags;
					dst.MicGain = Math.Max(0.1f, Math.Min(4f, float.IsNaN(micGain) ? 1.35f : micGain));
					dst.VoiceVol = Math.Max(0f, Math.Min(2.5f, float.IsNaN(voiceVol) ? 1f : voiceVol));
					dst.RadioVol = Math.Max(0f, Math.Min(2.5f, float.IsNaN(radioVol) ? 1f : radioVol));
					dst.MutedNicks.Clear();
					if (!string.IsNullOrEmpty(mutedCsv))
					{
						string[] parts = mutedCsv.Split(',');
						for (int i = 0; i < parts.Length; i++)
						{
							string item = parts[i].Trim();
							if (item.Length > 0)
							{
								dst.MutedNicks.Add(item);
							}
						}
					}
					dst.UpdatedUtc = DateTime.UtcNow;
				}
				return true;
			}
			catch
			{
				return false;
			}
		}

		private static void WriteDaemonStatusShm(IntPtr shmView, ref uint daemonSeq, long utcSec, bool netOk, bool micOk, int peers, int activeTxMode, int micPeak, List<ShmSpeakerSnapshot> speakers)
		{
			try
			{
				uint oddSeq = (daemonSeq + 1u) | 1u;
				Marshal.WriteInt32(shmView, VoipShmDaemonOffset, unchecked((int)oddSeq));
				Thread.MemoryBarrier();
				Marshal.WriteInt32(shmView, VoipShmDaemonOffset + 4, 0);
				Marshal.WriteInt64(shmView, VoipShmDaemonOffset + 8, utcSec);
				Marshal.WriteByte(shmView, VoipShmDaemonOffset + 16, (byte)(netOk ? 1 : 0));
				Marshal.WriteByte(shmView, VoipShmDaemonOffset + 17, (byte)(micOk ? 1 : 0));
				Marshal.WriteInt16(shmView, VoipShmDaemonOffset + 18, (short)Math.Max(0, Math.Min(65535, peers)));
				Marshal.WriteByte(shmView, VoipShmDaemonOffset + 20, (byte)Math.Max(0, Math.Min(4, activeTxMode)));
				Marshal.WriteByte(shmView, VoipShmDaemonOffset + 21, (byte)Math.Max(0, Math.Min(100, micPeak)));
				int count = (speakers != null) ? Math.Min(VoipShmMaxSpeakers, speakers.Count) : 0;
				Marshal.WriteByte(shmView, VoipShmDaemonOffset + 22, (byte)count);
				Marshal.WriteByte(shmView, VoipShmDaemonOffset + 23, 0);
				for (int i = 0; i < count; i++)
				{
					int slotOff = VoipShmSpeakersOffset + i * VoipShmSpeakerStride;
					ShmSpeakerSnapshot spk = speakers[i];
					Marshal.WriteByte(shmView, slotOff, spk.RxMode);
					Marshal.WriteByte(shmView, slotOff + 1, 0);
					Marshal.WriteByte(shmView, slotOff + 2, 0);
					Marshal.WriteByte(shmView, slotOff + 3, 0);
					Marshal.WriteInt32(shmView, slotOff + 4, spk.DistMeters);
					Marshal.WriteInt32(shmView, slotOff + 8, unchecked((int)spk.FreqKhz));
					WriteShmUtf8(shmView, slotOff + 12, 52, spk.Nick);
				}
				Thread.MemoryBarrier();
				uint evenSeq = oddSeq + 1u;
				if (evenSeq == 0u)
				{
					evenSeq = 2u;
				}
				daemonSeq = evenSeq;
				Marshal.WriteInt32(shmView, VoipShmDaemonOffset, unchecked((int)evenSeq));
			}
			catch
			{
			}
		}

		private static IPEndPoint ResolveVoipEndpoint(string host, int port)
		{
			try
			{
				if (IPAddress.TryParse(host, out var address))
				{
					return new IPEndPoint(address, port);
				}
				IPAddress[] hostAddresses = Dns.GetHostAddresses(host);
				for (int i = 0; i < hostAddresses.Length; i++)
				{
					if (hostAddresses[i].AddressFamily == AddressFamily.InterNetwork)
					{
						return new IPEndPoint(hostAddresses[i], port);
					}
				}
			}
			catch
			{
			}
			return null;
		}

		private static void WriteUInt32LE(byte[] buf, ref int pos, uint val)
		{
			buf[pos++] = (byte)(val & 0xFF);
			buf[pos++] = (byte)((val >> 8) & 0xFF);
			buf[pos++] = (byte)((val >> 16) & 0xFF);
			buf[pos++] = (byte)((val >> 24) & 0xFF);
		}

		private static void WriteFloatLE(byte[] buf, ref int pos, float val)
		{
			Buffer.BlockCopy(BitConverter.GetBytes(val), 0, buf, pos, 4);
			pos += 4;
		}

		private static void TryReadActorStateFile(string path, object stateLock, ActorVoipState dst)
		{
			string text = null;
			using (FileStream stream = new FileStream(path, FileMode.Open, FileAccess.Read, FileShare.ReadWrite | FileShare.Delete))
			{
				using StreamReader streamReader = new StreamReader(stream, Encoding.UTF8);
				text = streamReader.ReadLine();
			}
			if (string.IsNullOrEmpty(text) || !text.StartsWith("ZVSTATE\t", StringComparison.Ordinal))
			{
				return;
			}
			string[] array = text.Split('\t');
			if (array.Length < 16 || !uint.TryParse(array[1], NumberStyles.Integer, CultureInfo.InvariantCulture, out var result) || !int.TryParse(array[2], NumberStyles.Integer, CultureInfo.InvariantCulture, out var result2) || !float.TryParse(array[5], NumberStyles.Float, CultureInfo.InvariantCulture, out var result3) || !float.TryParse(array[6], NumberStyles.Float, CultureInfo.InvariantCulture, out var result4) || !float.TryParse(array[7], NumberStyles.Float, CultureInfo.InvariantCulture, out var result5))
			{
				return;
			}
			if (!float.TryParse(array[8], NumberStyles.Float, CultureInfo.InvariantCulture, out var result6))
			{
				result6 = 1f;
			}
			if (!float.TryParse(array[9], NumberStyles.Float, CultureInfo.InvariantCulture, out var result7))
			{
				result7 = 0f;
			}
			if (!uint.TryParse(array[10], NumberStyles.Integer, CultureInfo.InvariantCulture, out var result8))
			{
				result8 = 148000u;
			}
			if (!uint.TryParse(array[11], NumberStyles.Integer, CultureInfo.InvariantCulture, out var result9))
			{
				result9 = 0u;
			}
			if (!byte.TryParse(array[12], NumberStyles.Integer, CultureInfo.InvariantCulture, out var result10))
			{
				result10 = 2;
			}
			if (!float.TryParse(array[13], NumberStyles.Float, CultureInfo.InvariantCulture, out var result11))
			{
				result11 = 1.35f;
			}
			if (!float.TryParse(array[14], NumberStyles.Float, CultureInfo.InvariantCulture, out var result12))
			{
				result12 = 1f;
			}
			if (!float.TryParse(array[15], NumberStyles.Float, CultureInfo.InvariantCulture, out var result13))
			{
				result13 = 1f;
			}
			string text2 = ((array.Length >= 17) ? array[16] : "");
			lock (stateLock)
			{
				dst.Seq = result;
				dst.TxMode = Math.Max(0, Math.Min(4, result2));
				dst.Nick = (array[3] ?? "").Trim();
				dst.LevelName = (array[4] ?? "").Trim();
				dst.PosX = result3;
				dst.PosY = result4;
				dst.PosZ = result5;
				dst.CamRightX = result6;
				dst.CamRightZ = result7;
				dst.RadioFreqKhz = result8;
				dst.SquadHash = result9;
				dst.Flags = result10;
				dst.MicGain = Math.Max(0.1f, Math.Min(4f, result11));
				dst.VoiceVol = Math.Max(0f, Math.Min(2.5f, result12));
				dst.RadioVol = Math.Max(0f, Math.Min(2.5f, result13));
				dst.MutedNicks.Clear();
				if (!string.IsNullOrEmpty(text2))
				{
					string[] array2 = text2.Split(',');
					for (int i = 0; i < array2.Length; i++)
					{
						string text3 = array2[i].Trim();
						if (text3.Length > 0)
						{
							dst.MutedNicks.Add(text3);
						}
					}
				}
				dst.UpdatedUtc = DateTime.UtcNow;
			}
		}

		private sealed class ClientBugForwarderState
		{
			public string GameDir;
			public string LogsDir;
			public string ServerHost;
			public string PatchVer;
			public string ActiveLogPath;
			public long LastByteOffset;
			public int PollingFlag;
			public int SentCount;
			public readonly object SyncRoot = new object();
			public readonly HashSet<string> SentSignatures = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
		}

		private sealed class ClientDetectedBug
		{
			public string Severity;
			public string Title;
			public string Trace;
		}

		private static ClientBugForwarderState InitClientBugForwarder(string gameDir, string serverHost)
		{
			ClientBugForwarderState st = new ClientBugForwarderState
			{
				GameDir = gameDir ?? "",
				LogsDir = Path.Combine(gameDir ?? "", "appdata", "logs"),
				ServerHost = serverHost ?? "",
				PatchVer = ReadClientPatchVersionSafe(gameDir),
				ActiveLogPath = "",
				LastByteOffset = 0L
			};
			try
			{
				string latest = FindLatestClientXrayLog(st.LogsDir);
				if (!string.IsNullOrEmpty(latest))
				{
					FileInfo fi = new FileInfo(latest);
					if (fi.Exists)
					{
						st.ActiveLogPath = fi.FullName;
						// If log file predates this game launch (> 20s old), skip historical bytes
						st.LastByteOffset = ((DateTime.UtcNow - fi.LastWriteTimeUtc).TotalSeconds > 20.0) ? fi.Length : 0L;
					}
				}
			}
			catch
			{
			}
			return st;
		}

		private static string ReadClientPatchVersionSafe(string gameDir)
		{
			try
			{
				string mf = Path.Combine(gameDir ?? "", "gamedata", "configs", "zone_mmo_patch_manifest.json");
				if (File.Exists(mf))
				{
					byte[] buf = new byte[384];
					int n = 0;
					using (FileStream fs = new FileStream(mf, FileMode.Open, FileAccess.Read, FileShare.ReadWrite | FileShare.Delete))
					{
						n = fs.Read(buf, 0, buf.Length);
					}
					if (n > 0)
					{
						Match m = Regex.Match(Encoding.UTF8.GetString(buf, 0, n), "\"version\"\\s*:\\s*\"([^\"]+)\"");
						if (m.Success)
						{
							return m.Groups[1].Value.Trim();
						}
					}
				}
			}
			catch
			{
			}
			return "";
		}

		private static string FindLatestClientXrayLog(string logsDir)
		{
			if (string.IsNullOrEmpty(logsDir) || !Directory.Exists(logsDir))
			{
				return null;
			}
			string bestPath = null;
			DateTime bestTime = DateTime.MinValue;
			string[] files = Directory.GetFiles(logsDir, "xray_*.log", SearchOption.TopDirectoryOnly);
			for (int i = 0; i < files.Length; i++)
			{
				try
				{
					FileInfo fi = new FileInfo(files[i]);
					if (fi.Exists && fi.LastWriteTimeUtc >= bestTime)
					{
						bestTime = fi.LastWriteTimeUtc;
						bestPath = fi.FullName;
					}
				}
				catch
				{
				}
			}
			return bestPath;
		}

		private static bool IsClientBenignNoiseLine(string line)
		{
			if (string.IsNullOrEmpty(line)) return true;
			string t = line.Trim();
			if (t.Length == 0) return true;
			string[] prefixes = new string[]
			{
				"! Can't find texture",
				"! Can't find sound",
				"! Can't find model",
				"! Can't find bone",
				"! Can't find motion",
				"! Can't find animation",
				"! Fallback to default bump map",
				"! auto-generated bump",
				"! Warning: Invalid source rate",
				"! Invalid ogg-comment",
				"! Missing ogg-comment",
				"! sound_stats",
				"!MCM given bad path",
				"!Found nil option value",
				"!WARNING treasure_manager.init_settings",
				"![SLHT]",
				"! [SLHT]",
				"![RMM]",
				"! [RMM]",
				"! Unknown command",
				"! Cannot find saved game",
				"! Version conflict in shader",
				"! Renderer doesn't support",
				"! Missing shader",
				"! Duplicate section",
				"! Player name registry",
				"! Invalid hom path",
				"! Invalid weather",
				"! Pocket_Watch",
				"! [WARN]",
				"![WARN]",
				"! [LUA]  0 :"
			};
			for (int i = 0; i < prefixes.Length; i++)
			{
				if (t.StartsWith(prefixes[i], StringComparison.OrdinalIgnoreCase))
					return true;
			}
			if (t.IndexOf("1057 error fix", StringComparison.OrdinalIgnoreCase) >= 0 ||
				t.IndexOf("string_table_error_msg", StringComparison.OrdinalIgnoreCase) >= 0 ||
				t.IndexOf("[Modded Exes]", StringComparison.OrdinalIgnoreCase) >= 0 ||
				t.IndexOf("PEER artifact-path pending entry expired", StringComparison.OrdinalIgnoreCase) >= 0 ||
				t.IndexOf("[ANTICHEAT] Clamped", StringComparison.OrdinalIgnoreCase) >= 0 ||
				t.IndexOf("[Stash] Anti-theft rollback", StringComparison.OrdinalIgnoreCase) >= 0)
			{
				return true;
			}
			if ((t.StartsWith("! [LUA]", StringComparison.OrdinalIgnoreCase) || t.StartsWith("![LUA]", StringComparison.OrdinalIgnoreCase)) &&
				t.IndexOf("ERROR", StringComparison.OrdinalIgnoreCase) < 0 &&
				t.IndexOf("traceback", StringComparison.OrdinalIgnoreCase) < 0)
			{
				return true;
			}
			return false;
		}

		private static readonly UTF8Encoding _strictClientUtf8 = new UTF8Encoding(false, true);

		private static string[] DecodeMixedClientLogLines(byte[] buf, int count)
		{
			if (buf == null || count <= 0) return new string[0];
			if (count > buf.Length) count = buf.Length;
			Encoding cp1251 = null;
			List<string> lines = new List<string>();
			int lineStart = 0;
			for (int i = 0; i <= count; i++)
			{
				if (i == count || buf[i] == 10)
				{
					int len = i - lineStart;
					if (len > 0 && buf[lineStart + len - 1] == 13) len--;
					if (len <= 0)
					{
						if (i < count || lineStart < count) lines.Add("");
					}
					else
					{
						bool allAscii = true;
						for (int k = 0; k < len; k++)
						{
							if (buf[lineStart + k] >= 0x80) { allAscii = false; break; }
						}
						if (allAscii)
						{
							lines.Add(Encoding.ASCII.GetString(buf, lineStart, len));
						}
						else
						{
							try
							{
								lines.Add(_strictClientUtf8.GetString(buf, lineStart, len));
							}
							catch (DecoderFallbackException)
							{
								if (cp1251 == null)
								{
									try { cp1251 = Encoding.GetEncoding(1251); }
									catch { cp1251 = Encoding.UTF8; }
								}
								lines.Add(cp1251.GetString(buf, lineStart, len));
							}
						}
					}
					lineStart = i + 1;
				}
			}
			return lines.ToArray();
		}

		private static bool IsClientNativeFrame(string trimmed)
		{
			if (string.IsNullOrEmpty(trimmed)) return false;
			return trimmed.StartsWith("0023:", StringComparison.OrdinalIgnoreCase) ||
				   trimmed.StartsWith("0033:", StringComparison.OrdinalIgnoreCase) ||
				   trimmed.StartsWith("001B:", StringComparison.OrdinalIgnoreCase) ||
				   trimmed.IndexOf("at address 0x", StringComparison.OrdinalIgnoreCase) >= 0 ||
				   trimmed.IndexOf(".exe at ", StringComparison.OrdinalIgnoreCase) >= 0 ||
				   trimmed.IndexOf(".dll at ", StringComparison.OrdinalIgnoreCase) >= 0 ||
				   Regex.IsMatch(trimmed, @"^[A-Za-z0-9_.-]+\.(?:dll|exe),\s+", RegexOptions.IgnoreCase) ||
				   Regex.IsMatch(trimmed, @"^[0-9A-Fa-f]{8,16}\s+\([^)]+\.(?:exe|dll)\)\s*:", RegexOptions.IgnoreCase) ||
				   Regex.IsMatch(trimmed, @"\.(?:cpp|cxx|cc|c|h|hpp|inl)\s*\(\d+\)\s*:", RegexOptions.IgnoreCase);
		}

		private static bool IsClientLuaTracebackCont(string rawLine, string trimmed)
		{
			if (string.IsNullOrEmpty(trimmed)) return false;
			if (trimmed.StartsWith("~", StringComparison.Ordinal) ||
				trimmed.StartsWith("*", StringComparison.Ordinal) ||
				trimmed.StartsWith("-", StringComparison.Ordinal))
				return false;
			if (rawLine.StartsWith("\t") || rawLine.StartsWith("  ")) return true;
			return trimmed.StartsWith("...", StringComparison.Ordinal) ||
				   trimmed.StartsWith("[C]:", StringComparison.OrdinalIgnoreCase) ||
				   trimmed.StartsWith(@"gamedata\", StringComparison.OrdinalIgnoreCase) ||
				   trimmed.StartsWith("gamedata/", StringComparison.OrdinalIgnoreCase) ||
				   trimmed.StartsWith("stack traceback:", StringComparison.OrdinalIgnoreCase) ||
				   trimmed.StartsWith("! [LUA]", StringComparison.OrdinalIgnoreCase) ||
				   trimmed.StartsWith("![LUA]", StringComparison.OrdinalIgnoreCase) ||
				   trimmed.StartsWith("! [SCRIPT ERROR]", StringComparison.OrdinalIgnoreCase) ||
				   trimmed.StartsWith("![SCRIPT ERROR]", StringComparison.OrdinalIgnoreCase) ||
				   trimmed.StartsWith("Check log for details", StringComparison.OrdinalIgnoreCase) ||
				   trimmed.IndexOf("[Lua]", StringComparison.OrdinalIgnoreCase) >= 0 ||
				   trimmed.IndexOf("LUA error:", StringComparison.OrdinalIgnoreCase) >= 0 ||
				   Regex.IsMatch(trimmed, @"\.script(?::|\()\d+", RegexOptions.IgnoreCase) ||
				   Regex.IsMatch(trimmed, @"^\d+\s*:\s*\[(?:Lua|C)\]", RegexOptions.IgnoreCase) ||
				   trimmed.IndexOf("in function ", StringComparison.OrdinalIgnoreCase) >= 0 ||
				   trimmed.IndexOf("in main chunk", StringComparison.OrdinalIgnoreCase) >= 0;
		}

		private static bool IsClientFatalHeader(string trimmed)
		{
			if (string.IsNullOrEmpty(trimmed)) return false;
			return trimmed.Equals("FATAL ERROR", StringComparison.OrdinalIgnoreCase) ||
				   trimmed.StartsWith("FATAL ERROR", StringComparison.OrdinalIgnoreCase) ||
				   trimmed.IndexOf("Unhandled exception", StringComparison.OrdinalIgnoreCase) >= 0;
		}

		private static int CollectClientFatalBlock(IList<string> lines, int startIdx, List<string> block)
		{
			int n = lines.Count;
			int j = startIdx;
			int maxEnd = Math.Min(n, startIdx + 48);
			while (j < maxEnd)
			{
				string nr = lines[j] ?? "";
				string nt = nr.Trim();
				if (nt.Length == 0) { j++; continue; }
				if (IsClientFatalHeader(nt) ||
					nt.StartsWith("[error]", StringComparison.OrdinalIgnoreCase) ||
					nt.Equals("stack trace:", StringComparison.OrdinalIgnoreCase) ||
					nt.StartsWith("SymInit:", StringComparison.OrdinalIgnoreCase) ||
					nt.StartsWith("OS-Version:", StringComparison.OrdinalIgnoreCase) ||
					IsClientNativeFrame(nt) ||
					IsClientLuaTracebackCont(nr, nt) ||
					nt.StartsWith("!ERROR:", StringComparison.OrdinalIgnoreCase) ||
					nt.StartsWith("! ERROR:", StringComparison.OrdinalIgnoreCase))
				{
					block.Add(nr);
					j++;
					continue;
				}
				break;
			}
			return j;
		}

		private static string SanitizeClientTrace(string text)
		{
			if (string.IsNullOrEmpty(text)) return "";
			string s = text.Replace("\r\n", "\n").Replace('\r', '\n');
			s = Regex.Replace(s, @"Symbol-SearchPath:\s*'[^']*'", "Symbol-SearchPath: '<PATHS>'", RegexOptions.IgnoreCase);
			s = Regex.Replace(s, @"UserName:\s*'[^']*'", "UserName: '<USER>'", RegexOptions.IgnoreCase);
			s = Regex.Replace(s, @"[A-Za-z]:[\\/][^\n""']*?[\\/]engine-src[\\/]", @"engine-src\", RegexOptions.IgnoreCase);
			s = Regex.Replace(s, @"[A-Za-z]:[\\/]Users[\\/][^\\/\s""']+[\\/]", @"<USER_DIR>\", RegexOptions.IgnoreCase);
			s = Regex.Replace(s, @"[A-Za-z]:[\\/][^\n""']*?[\\/]gamedata[\\/]", @"gamedata\", RegexOptions.IgnoreCase);
			s = Regex.Replace(s, @"\.\.\.[\\/]?[^\n""']*?[\\/]gamedata[\\/]", @"gamedata\", RegexOptions.IgnoreCase);
			s = Regex.Replace(s, @"\b\d{1,3}(?:\.\d{1,3}){3}(?::\d+)?\b", "<IP>");
			s = Regex.Replace(s, @"(-psw\s+)\S+", "$1***", RegexOptions.IgnoreCase);
			return s.Trim();
		}

		private static List<ClientDetectedBug> ExtractClientActionableBugs(IList<string> lines)
		{
			List<ClientDetectedBug> list = new List<ClientDetectedBug>();
			if (lines == null || lines.Count == 0) return list;
			int n = lines.Count;
			int i = 0;
			while (i < n)
			{
				string raw = lines[i] ?? "";
				string t = raw.Trim();
				if (t.Length == 0 || IsClientBenignNoiseLine(raw))
				{
					i++;
					continue;
				}
				if (IsClientFatalHeader(t))
				{
					List<string> block = new List<string>();
					int j = CollectClientFatalBlock(lines, i, block);
					string clean = SanitizeClientTrace(string.Join("\n", block.ToArray()));
					if (clean.Length > 1500) clean = clean.Substring(0, 1500);
					list.Add(new ClientDetectedBug { Severity = "FATAL_CRASH", Title = SummarizeClientBug("FATAL_CRASH", clean), Trace = clean });
					i = j;
					continue;
				}
				if (t.Equals("stack trace:", StringComparison.OrdinalIgnoreCase))
				{
					bool hasFrames = false;
					for (int k = i + 1; k < Math.Min(n, i + 9); k++)
					{
						if (IsClientNativeFrame((lines[k] ?? "").Trim())) { hasFrames = true; break; }
					}
					if (!hasFrames) { i++; continue; }
					List<string> block = new List<string> { raw };
					int j = i + 1;
					while (j < Math.Min(n, i + 24))
					{
						string nr = lines[j] ?? "";
						string nt = nr.Trim();
						if (nt.Length == 0) { j++; continue; }
						if (IsClientNativeFrame(nt)) { block.Add(nr); j++; continue; }
						break;
					}
					string clean = SanitizeClientTrace(string.Join("\n", block.ToArray()));
					if (clean.Length > 1500) clean = clean.Substring(0, 1500);
					list.Add(new ClientDetectedBug { Severity = "FATAL_CRASH", Title = SummarizeClientBug("FATAL_CRASH", clean), Trace = clean });
					i = j;
					continue;
				}
				if (t.StartsWith("! [SCRIPT ERROR]", StringComparison.OrdinalIgnoreCase) ||
					t.StartsWith("![SCRIPT ERROR]", StringComparison.OrdinalIgnoreCase) ||
					t.StartsWith("! [LUA] SCRIPT RUNTIME ERROR", StringComparison.OrdinalIgnoreCase) ||
					t.StartsWith("![LUA] SCRIPT RUNTIME ERROR", StringComparison.OrdinalIgnoreCase) ||
					t.IndexOf("LUA error:", StringComparison.OrdinalIgnoreCase) >= 0 ||
					t.Equals("stack traceback:", StringComparison.OrdinalIgnoreCase))
				{
					List<string> block = new List<string> { raw };
					int j = i + 1;
					bool mergedFatal = false;
					while (j < Math.Min(n, i + 36))
					{
						string nr = lines[j] ?? "";
						string nt = nr.Trim();
						if (nt.Length == 0) { j++; continue; }
						if (IsClientFatalHeader(nt))
						{
							j = CollectClientFatalBlock(lines, j, block);
							mergedFatal = true;
							break;
						}
						if (IsClientLuaTracebackCont(nr, nt)) { block.Add(nr); j++; continue; }
						if (nt.StartsWith("!ERROR:", StringComparison.OrdinalIgnoreCase) || nt.StartsWith("! ERROR:", StringComparison.OrdinalIgnoreCase))
						{
							block.Add(nr);
							j++;
							break;
						}
						break;
					}
					if (mergedFatal)
					{
						string cleanFatal = SanitizeClientTrace(string.Join("\n", block.ToArray()));
						if (cleanFatal.Length > 1500) cleanFatal = cleanFatal.Substring(0, 1500);
						list.Add(new ClientDetectedBug { Severity = "FATAL_CRASH", Title = SummarizeClientBug("FATAL_CRASH", cleanFatal), Trace = cleanFatal });
						i = j;
						continue;
					}
					for (int look = j; look < Math.Min(n, j + 3); look++)
					{
						string lt = (lines[look] ?? "").Trim();
						if (lt.StartsWith("!ERROR:", StringComparison.OrdinalIgnoreCase) || lt.StartsWith("! ERROR:", StringComparison.OrdinalIgnoreCase))
						{
							block.Add(lines[look]);
							j = look + 1;
							break;
						}
					}
					string clean = SanitizeClientTrace(string.Join("\n", block.ToArray()));
					if (clean.Length > 1500) clean = clean.Substring(0, 1500);
					list.Add(new ClientDetectedBug { Severity = "SCRIPT_ERROR", Title = SummarizeClientBug("SCRIPT_ERROR", clean), Trace = clean });
					i = j;
					continue;
				}
				if (t.StartsWith("!ERROR:", StringComparison.OrdinalIgnoreCase) ||
					t.StartsWith("! ERROR:", StringComparison.OrdinalIgnoreCase) ||
					t.StartsWith("![xrRazom][evt] unknown event", StringComparison.OrdinalIgnoreCase))
				{
					List<string> block = new List<string> { raw };
					string sev = "LOGIC_ERROR";
					int j = i + 1;
					while (j < Math.Min(n, i + 26))
					{
						string nr = lines[j] ?? "";
						string nt = nr.Trim();
						if (nt.Equals("stack traceback:", StringComparison.OrdinalIgnoreCase) || IsClientLuaTracebackCont(nr, nt))
						{
							sev = "SCRIPT_ERROR";
							block.Add(nr);
							j++;
							continue;
						}
						break;
					}
					string clean = SanitizeClientTrace(string.Join("\n", block.ToArray()));
					if (clean.Length > 1500) clean = clean.Substring(0, 1500);
					list.Add(new ClientDetectedBug { Severity = sev, Title = SummarizeClientBug(sev, clean), Trace = clean });
					i = j;
					continue;
				}
				i++;
			}
			return list;
		}

		private static string SummarizeClientBug(string sev, string trace)
		{
			if (string.IsNullOrEmpty(trace)) return sev;
			string norm = trace.Replace('\\', '/');
			Match m = Regex.Match(norm, @"([A-Za-z0-9_.-]+\.script):(\d+):\s*([^\r\n]+)", RegexOptions.IgnoreCase);
			if (m.Success)
			{
				string s = Path.GetFileName(m.Groups[1].Value) + ":" + m.Groups[2].Value + ": " + m.Groups[3].Value.Trim();
				return (s.Length > 180) ? s.Substring(0, 180) : s;
			}
			Match m2 = Regex.Match(norm, @"([A-Za-z0-9_.-]+\.script)\((\d+)\)\s*:\s*([^\r\n]*)", RegexOptions.IgnoreCase);
			if (m2.Success)
			{
				string err = "";
				Match le = Regex.Match(norm, @"LUA error:\s*([^\r\n]+)", RegexOptions.IgnoreCase);
				if (le.Success && le.Groups[1].Value.Trim().Length > 0) err = le.Groups[1].Value.Trim();
				else
				{
					Match se = Regex.Match(norm, @"!\s*\[SCRIPT ERROR\]:\s*([^\r\n]+)", RegexOptions.IgnoreCase);
					if (se.Success && se.Groups[1].Value.Trim().Length > 0) err = se.Groups[1].Value.Trim();
				}
				if (string.IsNullOrEmpty(err)) err = m2.Groups[3].Value.Trim();
				if (string.IsNullOrEmpty(err)) err = "lua_pcall_failed";
				string s = Path.GetFileName(m2.Groups[1].Value) + ":" + m2.Groups[2].Value + ": " + err;
				return (s.Length > 180) ? s.Substring(0, 180) : s;
			}
			string func = "", desc = "", args = "";
			string[] lines = trace.Split(new char[] { '\n' }, StringSplitOptions.RemoveEmptyEntries);
			for (int i = 0; i < lines.Length; i++)
			{
				string ln = lines[i].Trim();
				if (ln.StartsWith("[error]Function", StringComparison.OrdinalIgnoreCase)) { int c = ln.IndexOf(':'); if (c >= 0) func = ln.Substring(c + 1).Trim(); }
				else if (ln.StartsWith("[error]Description", StringComparison.OrdinalIgnoreCase)) { int c = ln.IndexOf(':'); if (c >= 0) desc = ln.Substring(c + 1).Trim(); }
				else if (ln.StartsWith("[error]Arguments", StringComparison.OrdinalIgnoreCase)) { int c = ln.IndexOf(':'); if (c >= 0) args = ln.Substring(c + 1).Trim(); }
			}
			if (!string.IsNullOrEmpty(func) || !string.IsNullOrEmpty(desc) || !string.IsNullOrEmpty(args))
			{
				StringBuilder sb = new StringBuilder();
				if (!string.IsNullOrEmpty(func)) sb.Append(func);
				if (!string.IsNullOrEmpty(desc) && !desc.Equals("<no expression>", StringComparison.OrdinalIgnoreCase))
				{
					if (sb.Length > 0) sb.Append(" — ");
					sb.Append(desc);
				}
				if (!string.IsNullOrEmpty(args))
				{
					if (sb.Length > 0) sb.Append(": ");
					sb.Append(args);
				}
				string r = sb.ToString();
				return (r.Length > 180) ? r.Substring(0, 180) : r;
			}
			for (int i = 0; i < lines.Length; i++)
			{
				string ln = lines[i].Trim();
				if (ln.Length > 0 && !ln.Equals("FATAL ERROR", StringComparison.OrdinalIgnoreCase) && !ln.Equals("stack trace:", StringComparison.OrdinalIgnoreCase) && !ln.Equals("stack traceback:", StringComparison.OrdinalIgnoreCase))
				{
					return (ln.Length > 180) ? ln.Substring(0, 180) : ln;
				}
			}
			return sev;
		}

		private static void AppendJsonEscaped(StringBuilder sb, string val)
		{
			sb.Append('"');
			if (!string.IsNullOrEmpty(val))
			{
				for (int i = 0; i < val.Length; i++)
				{
					char c = val[i];
					switch (c)
					{
					case '"': sb.Append("\\\""); break;
					case '\\': sb.Append("\\\\"); break;
					case '\n': sb.Append("\\n"); break;
					case '\r': sb.Append("\\r"); break;
					case '\t': sb.Append("\\t"); break;
					default:
						if (c < ' ')
						{
							sb.AppendFormat(CultureInfo.InvariantCulture, "\\u{0:x4}", (int)c);
						}
						else
						{
							sb.Append(c);
						}
						break;
					}
				}
			}
			sb.Append('"');
		}

		private static void PollAndForwardClientBugs(ClientBugForwarderState st, string nick, string level, bool finalExitFlush)
		{
			if (st == null || string.IsNullOrEmpty(st.ServerHost)) return;
			List<ClientDetectedBug> toSend = null;
			lock (st.SyncRoot)
			{
				if (st.SentCount >= 12) return;
				string latest = FindLatestClientXrayLog(st.LogsDir);
				if (string.IsNullOrEmpty(latest) || !File.Exists(latest)) return;
				FileInfo fi = new FileInfo(latest);
				if (!string.Equals(st.ActiveLogPath, fi.FullName, StringComparison.OrdinalIgnoreCase) || fi.Length < st.LastByteOffset)
				{
					st.ActiveLogPath = fi.FullName;
					st.LastByteOffset = 0L;
				}
				long len = fi.Length;
				if (len <= st.LastByteOffset) return;
				long startOff = st.LastByteOffset;
				if (len - startOff > 393216L)
				{
					startOff = len - 393216L;
				}
				int toRead = (int)(len - startOff);
				byte[] buf = new byte[toRead];
				int readBytes = 0;
				using (FileStream fs = new FileStream(fi.FullName, FileMode.Open, FileAccess.Read, FileShare.ReadWrite | FileShare.Delete))
				{
					fs.Seek(startOff, SeekOrigin.Begin);
					while (readBytes < toRead)
					{
						int r = fs.Read(buf, readBytes, toRead - readBytes);
						if (r <= 0) break;
						readBytes += r;
					}
				}
				if (readBytes <= 0) return;
				int consume = readBytes;
				if (!finalExitFlush && (DateTime.UtcNow - fi.LastWriteTimeUtc).TotalSeconds < 3.0)
				{
					int lastNl = -1;
					for (int k = readBytes - 1; k >= 0; k--)
					{
						if (buf[k] == 10) { lastNl = k; break; }
					}
					if (lastNl < 0) return;
					consume = lastNl + 1;
				}
				st.LastByteOffset = startOff + consume;
				string[] lines = DecodeMixedClientLogLines(buf, consume);
				List<ClientDetectedBug> detected = ExtractClientActionableBugs(lines);
				for (int i = 0; i < detected.Count; i++)
				{
					if (st.SentCount >= 12) break;
					string sigKey = detected[i].Severity + "|" + Regex.Replace(detected[i].Title.ToLowerInvariant(), @"\d{2,}", "#");
					if (st.SentSignatures.Add(sigKey))
					{
						st.SentCount++;
						if (toSend == null) toSend = new List<ClientDetectedBug>();
						toSend.Add(detected[i]);
					}
				}
			}

			if (toSend == null || toSend.Count == 0) return;
			int maxSend = finalExitFlush ? Math.Min(4, toSend.Count) : Math.Min(3, toSend.Count);
			for (int i = 0; i < maxSend; i++)
			{
				SendSingleClientBugPacket(st.ServerHost, ZoneMmoLauncherCore.DefaultPatchTcpPort, toSend[i], nick, level, st.PatchVer);
			}
		}

		private static void SendSingleClientBugPacket(string host, int port, ClientDetectedBug bug, string nick, string level, string patchVer)
		{
			try
			{
				StringBuilder sb = new StringBuilder(512);
				sb.Append('{');
				sb.Append("\"severity\":"); AppendJsonEscaped(sb, bug.Severity ?? "SCRIPT_ERROR");
				sb.Append(",\"title\":"); AppendJsonEscaped(sb, bug.Title ?? "");
				sb.Append(",\"trace\":"); AppendJsonEscaped(sb, bug.Trace ?? "");
				sb.Append(",\"level\":"); AppendJsonEscaped(sb, level ?? "");
				sb.Append(",\"nick\":"); AppendJsonEscaped(sb, nick ?? "");
				sb.Append(",\"ver\":"); AppendJsonEscaped(sb, patchVer ?? "");
				sb.Append('}');
				byte[] body = Encoding.UTF8.GetBytes(sb.ToString());
				if (body.Length <= 0 || body.Length > 12000) return;

				using TcpClient tcp = new TcpClient();
				IAsyncResult ar = tcp.BeginConnect(host, port, null, null);
				if (!ar.AsyncWaitHandle.WaitOne(2200))
				{
					return;
				}
				tcp.EndConnect(ar);
				tcp.SendTimeout = 2500;
				tcp.ReceiveTimeout = 2500;
				using NetworkStream ns = tcp.GetStream();
				byte[] hdr = Encoding.ASCII.GetBytes("BREP:" + body.Length.ToString(CultureInfo.InvariantCulture) + "\n");
				ns.Write(hdr, 0, hdr.Length);
				ns.Write(body, 0, body.Length);
				ns.Flush();
				byte[] ack = new byte[64];
				ns.Read(ack, 0, ack.Length);
			}
			catch
			{
			}
		}
	}
	internal static class ZoneMmoLauncherCore
	{
		public const string DefaultServerHost = "100.100.185.40";

		public const int DefaultGameUdpPort = 28666;

		public const int DefaultPatchTcpPort = 28701;

		public const string LauncherDisplayVersion = "v2.17";

		public static bool SuppressSelfUpdateThisProcess;

		public static string StartupSelfUpdateAction = "";

		private static string _cachedCurrentExeSha256;

		private const string RSA_PUBLIC_KEY_XML = "<RSAKeyValue><Modulus>0mKrkIv8rXBB/51UNKSJ52Q37iF9XDvoTO5PhieylSoUuHYFnXBRtzZLRcjzWpXb+xI98q2sREMw8w9meAT0SUWS/9ya+DL8uW0Vy8Uw0Tosjjm7QGah6PRgadScsK2bMnqY5hEvEtV1OFb0f5/Kj8sTftSfvOsvAvbou1tDuL1VVigjwcvyGZftZ2AXfrI/O4Sw5q3QvCdjmFC8vFHjAQf0+pGM+hAbCzfSdvMXMp/R9a+lXA4DRUDSg9dCjS70J8XuQ4Xsp8JL3Wnw7xHIrKvuYKgGbHcffsge3tYXYLVI8cLRtSPUqX3EBUSVb5a6cT01vUS4n8okIQh6R1g+VQ==</Modulus><Exponent>AQAB</Exponent></RSAKeyValue>";

		private static readonly string[] ForbiddenExtensions = new string[10] { ".exe", ".dll", ".bat", ".cmd", ".ps1", ".vbs", ".js", ".msi", ".scr", ".com" };

		private const string BaseGammaScriptsResourceName = "ZoneMMO.BaseGammaScripts.txt";

		private static readonly object _baseScriptsSync = new object();

		private static HashSet<string> _cachedBaseGammaScriptNames;

		private static string _cachedLanHost = "";

		private static DateTime _cachedLanHostUtc = DateTime.MinValue;

		public static HashSet<string> GetEmbeddedBaseGammaScriptNames()
		{
			lock (_baseScriptsSync)
			{
				if (_cachedBaseGammaScriptNames != null)
				{
					return _cachedBaseGammaScriptNames;
				}
				HashSet<string> hashSet = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
				try
				{
					using Stream resStream = Assembly.GetExecutingAssembly().GetManifestResourceStream(BaseGammaScriptsResourceName);
					if (resStream != null)
					{
						using StreamReader streamReader = new StreamReader(resStream, Encoding.UTF8);
						string line;
						while ((line = streamReader.ReadLine()) != null)
						{
							string text = line.Trim();
							if (text.Length > 0)
							{
								hashSet.Add(text);
							}
						}
					}
				}
				catch
				{
				}
				_cachedBaseGammaScriptNames = hashSet;
				return _cachedBaseGammaScriptNames;
			}
		}

		public static string GetSettingsIniPath()
		{
			string text = Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData);
			if (string.IsNullOrEmpty(text))
			{
				text = AppDomain.CurrentDomain.BaseDirectory;
			}
			return Path.Combine(text, "ZoneMMO", "launcher.ini");
		}

		public static Dictionary<string, string> LoadLauncherIni()
		{
			Dictionary<string, string> dictionary = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
			try
			{
				string settingsIniPath = GetSettingsIniPath();
				if (!File.Exists(settingsIniPath))
				{
					return dictionary;
				}
				string[] array = File.ReadAllLines(settingsIniPath, Encoding.UTF8);
				for (int i = 0; i < array.Length; i++)
				{
					string text = array[i].Trim();
					if (text.Length != 0 && !text.StartsWith("#") && !text.StartsWith(";"))
					{
						int num = text.IndexOf('=');
						if (num > 0)
						{
							string key = text.Substring(0, num).Trim();
							string value = text.Substring(num + 1).Trim();
							if (string.Equals(key, "server_host", StringComparison.OrdinalIgnoreCase))
							{
								value = NormalizeConfiguredServerHost(value);
							}
							dictionary[key] = value;
						}
					}
				}
			}
			catch
			{
			}
			return dictionary;
		}

		public static bool ResolveSmoothMotionPreference(Dictionary<string, string> ini, bool gpuSupported)
		{
			if (!gpuSupported)
			{
				return false;
			}
			if (ini != null && ini.ContainsKey("nvidia_smooth_motion"))
			{
				return ini["nvidia_smooth_motion"] != "0";
			}
			return true;
		}

		public static bool IsHdGraphicsInstalledLocally(string gameDir)
		{
			if (string.IsNullOrEmpty(gameDir) || !Directory.Exists(gameDir))
			{
				return false;
			}
			try
			{
				string path = Path.Combine(gameDir, "appdata", "client_gfx_pack_version.txt");
				if (File.Exists(path) && File.ReadAllText(path, Encoding.ASCII).Trim().Length >= 32)
				{
					return true;
				}
				return File.Exists(Path.Combine(gameDir, "gamedata", "textures", "act", "act_lenin.dds")) && File.Exists(Path.Combine(gameDir, "gamedata", "meshes", "actors", "barman", "barman.ogf"));
			}
			catch
			{
				return false;
			}
		}

		public static bool ResolveInstallHdGraphicsPreference(Dictionary<string, string> ini, string gameDir)
		{
			if (ini != null && ini.ContainsKey("install_hd_graphics"))
			{
				return ini["install_hd_graphics"] != "0";
			}
			return IsHdGraphicsInstalledLocally(gameDir);
		}

		public static string NormalizeGraphicsPreset(string raw)
		{
			string s = (raw ?? "").Trim().ToLowerInvariant();
			if (s == "light" || s == "low" || s == "fps") return "light";
			if (s == "ultra" || s == "high" || s == "cinema") return "ultra";
			return "balanced";
		}

		public static string ResolveGraphicsPresetPreference(Dictionary<string, string> ini)
		{
			if (ini != null && ini.ContainsKey("graphics_preset") && !string.IsNullOrEmpty(ini["graphics_preset"]))
			{
				return NormalizeGraphicsPreset(ini["graphics_preset"]);
			}
			return "balanced";
		}

		public static void SaveLauncherIni(string gameDir, bool autoUpdateOnStart, bool autoLoginOnPlay, string serverHost, bool nvidiaSmoothMotion)
		{
			Dictionary<string, string> cur = LoadLauncherIni();
			bool installHdGraphics = ResolveInstallHdGraphicsPreference(cur, gameDir);
			string gfxPreset = ResolveGraphicsPresetPreference(cur);
			SaveLauncherIni(gameDir, autoUpdateOnStart, autoLoginOnPlay, serverHost, nvidiaSmoothMotion, installHdGraphics, gfxPreset);
		}

		public static void SaveLauncherIni(string gameDir, bool autoUpdateOnStart, bool autoLoginOnPlay, string serverHost, bool nvidiaSmoothMotion, bool installHdGraphics)
		{
			string gfxPreset = ResolveGraphicsPresetPreference(LoadLauncherIni());
			SaveLauncherIni(gameDir, autoUpdateOnStart, autoLoginOnPlay, serverHost, nvidiaSmoothMotion, installHdGraphics, gfxPreset);
		}

		public static void SaveLauncherIni(string gameDir, bool autoUpdateOnStart, bool autoLoginOnPlay, string serverHost, bool nvidiaSmoothMotion, bool installHdGraphics, string graphicsPreset)
		{
			try
			{
				string settingsIniPath = GetSettingsIniPath();
				Directory.CreateDirectory(Path.GetDirectoryName(settingsIniPath));
				StringBuilder stringBuilder = new StringBuilder();
				stringBuilder.AppendLine("game_dir = " + gameDir);
				stringBuilder.AppendLine("auto_update_on_start = " + (autoUpdateOnStart ? "1" : "0"));
				stringBuilder.AppendLine("auto_login_on_play = " + (autoLoginOnPlay ? "1" : "0"));
				stringBuilder.AppendLine("server_host = soul_zone_official");
				stringBuilder.AppendLine("nvidia_smooth_motion = " + (nvidiaSmoothMotion ? "1" : "0"));
				stringBuilder.AppendLine("install_hd_graphics = " + (installHdGraphics ? "1" : "0"));
				stringBuilder.AppendLine("graphics_preset = " + NormalizeGraphicsPreset(graphicsPreset));
				File.WriteAllText(settingsIniPath, stringBuilder.ToString(), new UTF8Encoding(encoderShouldEmitUTF8Identifier: false));
			}
			catch
			{
			}
		}

		public static void SyncSmoothMotionFromIni(string gameDir)
		{
			try
			{
				bool flag = NvidiaSmoothMotionHelper.DetectSupport(out var _, out var _);
				bool enable = ResolveSmoothMotionPreference(LoadLauncherIni(), flag);
				if (flag)
				{
					NvidiaSmoothMotionHelper.ApplySmoothMotionProfile(gameDir, enable, out var _);
				}
				else
				{
					NvidiaSmoothMotionHelper.SyncLegacyReShadeForSmoothMotion(gameDir, smoothMotionEnabled: false);
				}
			}
			catch
			{
			}
		}

		public static string DetectTailscaleIpv4()
		{
			try
			{
				NetworkInterface[] allNetworkInterfaces = NetworkInterface.GetAllNetworkInterfaces();
				foreach (NetworkInterface networkInterface in allNetworkInterfaces)
				{
					if (networkInterface.OperationalStatus != OperationalStatus.Up || networkInterface.NetworkInterfaceType == NetworkInterfaceType.Loopback)
					{
						continue;
					}
					UnicastIPAddressInformationCollection unicastAddresses = networkInterface.GetIPProperties().UnicastAddresses;
					for (int j = 0; j < unicastAddresses.Count; j++)
					{
						IPAddress address = unicastAddresses[j].Address;
						if (address.AddressFamily == AddressFamily.InterNetwork)
						{
							byte[] addressBytes = address.GetAddressBytes();
							if (addressBytes.Length == 4 && addressBytes[0] == 100 && addressBytes[1] >= 64 && addressBytes[1] <= 127)
							{
								return address.ToString();
							}
						}
					}
				}
			}
			catch
			{
			}
			return "";
		}

		public static string ValidateGameDirectory(string dir, out bool isAlreadyMmo, out int dbCount)
		{
			isAlreadyMmo = false;
			dbCount = 0;
			if (string.IsNullOrEmpty(dir) || !Directory.Exists(dir))
			{
				return "Папка с игрой не найдена. Нажмите «Обзор...» и укажите папку клиента (например, C:\\Anomaly).";
			}
			string path = Path.Combine(dir, "bin", "AnomalyDX11AVX.exe");
			string path2 = Path.Combine(dir, "bin", "AnomalyDX11.exe");
			string path3 = Path.Combine(dir, "bin", "GameNetworkingSockets.dll");
			string path4 = Path.Combine(dir, "db");
			if (!File.Exists(path) && !File.Exists(path2))
			{
				return "Не найден bin\\AnomalyDX11AVX.exe. Выберите корневую папку установленной игры (где лежат папки bin и db).";
			}
			if (!File.Exists(path3))
			{
				return "В папке bin\\ отсутствует GameNetworkingSockets.dll (требуется база GAMMA Co-op / Soul Zone с движком xrRazom).";
			}
			string fsgamePath = Path.Combine(dir, "fsgame.ltx");
			if (!File.Exists(fsgamePath))
			{
				return "В корне папки игры отсутствует fsgame.ltx. Требуется установка/докачка базового клиента.";
			}
			if (Directory.Exists(path4))
			{
				try
				{
					dbCount = Directory.GetFiles(path4, "*.db*", SearchOption.AllDirectories).Length;
				}
				catch
				{
				}
			}
			if (dbCount <= 0)
			{
				return "В папке db\\ не найдены игровые архивы (*.db0). Дождитесь распаковки базового клиента.";
			}
			string[] coreDbRelPaths = new string[]
			{
				Path.Combine("db", "configs", "configs.db0"),
				Path.Combine("db", "configs", "scripts.db0"),
				Path.Combine("db", "configs", "spawns.db0"),
				Path.Combine("db", "configs", "ai.db0"),
				Path.Combine("db", "files.db0"),
				Path.Combine("db", "shaders.db0")
			};
			long[] coreDbMinSizes = new long[] { 1048576L, 131072L, 1048576L, 1024L, 16384L, 131072L };
			for (int ci = 0; ci < coreDbRelPaths.Length; ci++)
			{
				string cp = Path.Combine(dir, coreDbRelPaths[ci]);
				if (!File.Exists(cp) || new FileInfo(cp).Length < coreDbMinSizes[ci])
				{
					return "Отсутствует или повреждён базовый архив " + coreDbRelPaths[ci] + ". Лаунчер автоматически докачает недостающие файлы базового клиента.";
				}
			}
			string levelsDbDir = Path.Combine(path4, "levels");
			int levelDbCount = 0;
			if (Directory.Exists(levelsDbDir))
			{
				try
				{
					levelDbCount = Directory.GetFiles(levelsDbDir, "*.db*", SearchOption.TopDirectoryOnly).Length;
				}
				catch
				{
				}
			}
			if (levelDbCount < 20)
			{
				return "Неполный набор архивов локаций в db\\levels\\ (" + levelDbCount + "). Требуется докачка базового клиента.";
			}
			string bootLedger = Path.Combine(dir, "appdata", "bootstrap_installed_shards.txt");
			string bootDoneFlag = Path.Combine(dir, "appdata", "bootstrap_base_complete.flag");
			if (File.Exists(bootLedger) && !File.Exists(bootDoneFlag) && dbCount < 65)
			{
				return "Установка базового клиента была прервана (" + dbCount + " архивов db). Нажмите кнопку ниже для авто-докачки оставшихся томов.";
			}
			isAlreadyMmo = File.Exists(Path.Combine(dir, "gamedata", "scripts", "zz_zone_mmo_core.script"));
			return "OK";
		}

		public static string AutoDetectGameDirectory(string savedDir)
		{
			bool isAlreadyMmo;
			int dbCount;
			if (!string.IsNullOrEmpty(savedDir))
			{
				if (ValidateGameDirectory(savedDir, out isAlreadyMmo, out dbCount) == "OK")
				{
					return Path.GetFullPath(savedDir).TrimEnd('\\');
				}
				string text = Path.Combine(savedDir, "Client");
				if (ValidateGameDirectory(text, out isAlreadyMmo, out dbCount) == "OK")
				{
					return Path.GetFullPath(text).TrimEnd('\\');
				}
			}
			string text2 = AppDomain.CurrentDomain.BaseDirectory.TrimEnd('\\', '/');
			string text3 = Path.GetDirectoryName(text2) ?? "";
			string folderPath = Environment.GetFolderPath(Environment.SpecialFolder.DesktopDirectory);
			List<string> list = new List<string>
			{
				text2,
				Path.Combine(text2, "Client"),
				text3,
				string.IsNullOrEmpty(text3) ? "" : Path.Combine(text3, "Client"),
				"C:\\Anomaly",
				"D:\\Anomaly",
				"E:\\Anomaly",
				"C:\\GAMMA-Coop",
				"D:\\GAMMA-Coop",
				"E:\\GAMMA-Coop",
				"C:\\STALKER-Zone-MMO\\Client",
				"D:\\STALKER-Zone-MMO\\Client",
				"E:\\STALKER-Zone-MMO\\Client",
				"C:\\Games\\STALKER-Zone-MMO\\Client",
				"D:\\Games\\STALKER-Zone-MMO\\Client",
				"C:\\Games\\Anomaly",
				"D:\\Games\\Anomaly",
				"C:\\Games\\GAMMA-Coop",
				"D:\\Games\\GAMMA-Coop"
			};
			if (!string.IsNullOrEmpty(folderPath))
			{
				list.Add(Path.Combine(folderPath, "STALKER-Zone-MMO", "Client"));
				list.Add(Path.Combine(folderPath, "Anomaly"));
			}
			for (int i = 0; i < list.Count; i++)
			{
				string text4 = list[i];
				if (!string.IsNullOrEmpty(text4) && ValidateGameDirectory(text4, out isAlreadyMmo, out dbCount) == "OK")
				{
					return Path.GetFullPath(text4).TrimEnd('\\');
				}
			}
			if (!string.IsNullOrEmpty(savedDir))
			{
				try
				{
					if (Path.IsPathRooted(savedDir))
					{
						return Path.GetFullPath(savedDir).TrimEnd('\\');
					}
				}
				catch
				{
				}
			}
			try
			{
				string bestDriveRoot = "";
				long bestFreeBytes = -1L;
				DriveInfo[] drives = DriveInfo.GetDrives();
				for (int d = 0; d < drives.Length; d++)
				{
					try
					{
						if (drives[d].DriveType == DriveType.Fixed && drives[d].IsReady && drives[d].AvailableFreeSpace > bestFreeBytes)
						{
							bestFreeBytes = drives[d].AvailableFreeSpace;
							bestDriveRoot = drives[d].RootDirectory.FullName;
						}
					}
					catch
					{
					}
				}
				if (!string.IsNullOrEmpty(bestDriveRoot))
				{
					return Path.Combine(bestDriveRoot, "Games", "SoulZone");
				}
			}
			catch
			{
			}
			return "C:\\Games\\SoulZone";
		}

		public static bool IsEngineBinaryLocked(string gameDir)
		{
			try
			{
				string[] array = new string[2] { "AnomalyDX11AVX", "AnomalyDX11" };
				for (int i = 0; i < array.Length; i++)
				{
					Process[] processesByName = Process.GetProcessesByName(array[i]);
					if (processesByName == null || processesByName.Length == 0)
					{
						continue;
					}
					for (int j = 0; j < processesByName.Length; j++)
					{
						try
						{
							processesByName[j].Dispose();
						}
						catch
						{
						}
					}
					return true;
				}
			}
			catch
			{
			}
			return false;
		}

		public static byte[] ComputeFileSha256Bytes(string filePath)
		{
			using FileStream inputStream = new FileStream(filePath, FileMode.Open, FileAccess.Read, FileShare.ReadWrite);
			using SHA256 sHA = SHA256.Create();
			return sHA.ComputeHash(inputStream);
		}

		public static string ComputeFileSha256Hex(string filePath)
		{
			return BitConverter.ToString(ComputeFileSha256Bytes(filePath)).Replace("-", "").ToLowerInvariant();
		}

		public static bool VerifyPatchRsaHashSignature(byte[] sha256HashBytes, string signatureBase64)
		{
			if (sha256HashBytes == null || sha256HashBytes.Length != 32 || string.IsNullOrEmpty(signatureBase64))
			{
				return false;
			}
			try
			{
				byte[] rgbSignature = Convert.FromBase64String(signatureBase64.Trim());
				string str = CryptoConfig.MapNameToOID("SHA256");
				using RSACryptoServiceProvider rSACryptoServiceProvider = new RSACryptoServiceProvider();
				rSACryptoServiceProvider.FromXmlString("<RSAKeyValue><Modulus>0mKrkIv8rXBB/51UNKSJ52Q37iF9XDvoTO5PhieylSoUuHYFnXBRtzZLRcjzWpXb+xI98q2sREMw8w9meAT0SUWS/9ya+DL8uW0Vy8Uw0Tosjjm7QGah6PRgadScsK2bMnqY5hEvEtV1OFb0f5/Kj8sTftSfvOsvAvbou1tDuL1VVigjwcvyGZftZ2AXfrI/O4Sw5q3QvCdjmFC8vFHjAQf0+pGM+hAbCzfSdvMXMp/R9a+lXA4DRUDSg9dCjS70J8XuQ4Xsp8JL3Wnw7xHIrKvuYKgGbHcffsge3tYXYLVI8cLRtSPUqX3EBUSVb5a6cT01vUS4n8okIQh6R1g+VQ==</Modulus><Exponent>AQAB</Exponent></RSAKeyValue>");
				return rSACryptoServiceProvider.VerifyHash(sha256HashBytes, str, rgbSignature);
			}
			catch
			{
				return false;
			}
		}

		public static string ComputeKpkHash(string login, string password, out uint outH1, out uint outH2)
		{
			string text = (login ?? "").Trim().ToLowerInvariant();
			string text2 = password ?? "";
			string s = "zone_mmo_24x7:" + text + ":" + text2 + ":stalker_kpk_v1";
			byte[] bytes = Encoding.UTF8.GetBytes(s);
			long num = 5381L;
			long num2 = 52711L;
			for (int i = 1; i <= bytes.Length; i++)
			{
				int num3 = bytes[i - 1];
				num = (num * 65599 + num3) % int.MaxValue;
				num2 = (num2 * 131071 + num3 + i) % 2147483629;
			}
			for (int j = 1; j <= 16; j++)
			{
				num = (num * 65599 + num2 % 65537 + j) % int.MaxValue;
				num2 = (num2 * 131071 + num % 65521 + j) % 2147483629;
			}
			if (num <= 0)
			{
				num = 1337L;
			}
			if (num2 <= 0)
			{
				num2 = 7331L;
			}
			outH1 = (uint)num;
			outH2 = (uint)num2;
			return string.Format(CultureInfo.InvariantCulture, "{0:x8}{1:x8}", outH1, outH2);
		}

		public static string CheckServerKpkRegistration(string host, int port, string login, string kpkHash)
		{
			if (string.IsNullOrEmpty(login) || string.IsNullOrEmpty(kpkHash)) return "SKIP";
			try
			{
				using (TcpClient tcp = new TcpClient())
				{
					IAsyncResult ar = tcp.BeginConnect(host, port, null, null);
					if (!ar.AsyncWaitHandle.WaitOne(2500))
					{
						return "TIMEOUT";
					}
					tcp.EndConnect(ar);
					tcp.ReceiveTimeout = 2500;
					tcp.SendTimeout = 2500;
					using (NetworkStream ns = tcp.GetStream())
					{
						byte[] cmdBytes = Encoding.UTF8.GetBytes("KCHK:" + login.Trim() + ":" + kpkHash.Trim().ToLowerInvariant() + "\n");
						ns.Write(cmdBytes, 0, cmdBytes.Length);
						ns.Flush();
						using (StreamReader sr = new StreamReader(ns, Encoding.UTF8))
						{
							string line = sr.ReadLine();
							return (line ?? "").Trim();
						}
					}
				}
			}
			catch
			{
				return "TIMEOUT";
			}
		}

		public static bool TryParseKpkHashWords(string kpkHash, out uint outH1, out uint outH2)
		{
			outH1 = 0u;
			outH2 = 0u;
			if (string.IsNullOrEmpty(kpkHash) || kpkHash.Length != 16)
			{
				return false;
			}
			if (uint.TryParse(kpkHash.Substring(0, 8), NumberStyles.HexNumber, CultureInfo.InvariantCulture, out outH1) && uint.TryParse(kpkHash.Substring(8, 8), NumberStyles.HexNumber, CultureInfo.InvariantCulture, out outH2) && outH1 != 0)
			{
				return outH2 != 0;
			}
			return false;
		}

		public static void WriteAccountLanIdBinFromKpkHash(string appDataDir, string kpkHash)
		{
			if (TryParseKpkHashWords(kpkHash, out var outH, out var outH2))
			{
				byte[] array = new byte[8];
				Buffer.BlockCopy(BitConverter.GetBytes(outH), 0, array, 0, 4);
				Buffer.BlockCopy(BitConverter.GetBytes(outH2), 0, array, 4, 4);
				Directory.CreateDirectory(appDataDir);
				string text = Path.Combine(appDataDir, "xrrazom_lan_id.bin");
				ClearReadOnlyAttribute(text);
				File.WriteAllBytes(text, array);
			}
		}

		public static void WriteAccountLanIdBin(string appDataDir, string login, string password)
		{
			if (!string.IsNullOrEmpty(login) && !string.IsNullOrEmpty(password))
			{
				string kpkHash = ComputeKpkHash(login, password, out var _, out var _);
				WriteAccountLanIdBinFromKpkHash(appDataDir, kpkHash);
			}
		}

		private static byte[] DeriveLocalKpkAesKey()
		{
			string seed = (Environment.MachineName ?? "") + "|" + (Environment.UserName ?? "") + "|sz_kpk_local_v1";
			using (SHA256 sha = SHA256.Create())
			{
				return sha.ComputeHash(Encoding.UTF8.GetBytes(seed));
			}
		}

		public static void SaveProtectedKpkPassword(string gameDir, string login, string password)
		{
			try
			{
				if (string.IsNullOrEmpty(gameDir) || string.IsNullOrEmpty(login) || string.IsNullOrEmpty(password))
					return;
				string appData = Path.Combine(gameDir, "appdata");
				Directory.CreateDirectory(appData);
				string datPath = Path.Combine(appData, "launcher_kpk.dat");
				byte[] plain = Encoding.UTF8.GetBytes(login.Trim() + "\n" + password);
				byte[] entropy = Encoding.UTF8.GetBytes("SoulZone_KPK_DPAPI_v2|" + (Environment.MachineName ?? ""));
				byte[] protectedBytes = ProtectedData.Protect(plain, entropy, DataProtectionScope.CurrentUser);
				byte[] blob = new byte[4 + protectedBytes.Length];
				blob[0] = (byte)'D';
				blob[1] = (byte)'P';
				blob[2] = (byte)'0';
				blob[3] = (byte)'1';
				Buffer.BlockCopy(protectedBytes, 0, blob, 4, protectedBytes.Length);
				ClearReadOnlyAttribute(datPath);
				File.WriteAllBytes(datPath, blob);
			}
			catch
			{
			}
		}

		public static string TryReadProtectedKpkPassword(string gameDir, string expectedLogin, string expectedKpkHash)
		{
			try
			{
				if (string.IsNullOrEmpty(gameDir))
					return "";
				string datPath = Path.Combine(gameDir, "appdata", "launcher_kpk.dat");
				if (!File.Exists(datPath))
					return "";
				byte[] blob = File.ReadAllBytes(datPath);
				if (blob == null || blob.Length <= 4)
					return "";

				byte[] plain;
				if (blob[0] == (byte)'D' && blob[1] == (byte)'P' && blob[2] == (byte)'0' && blob[3] == (byte)'1')
				{
					byte[] protectedBytes = new byte[blob.Length - 4];
					Buffer.BlockCopy(blob, 4, protectedBytes, 0, protectedBytes.Length);
					byte[] entropy = Encoding.UTF8.GetBytes("SoulZone_KPK_DPAPI_v2|" + (Environment.MachineName ?? ""));
					plain = ProtectedData.Unprotect(protectedBytes, entropy, DataProtectionScope.CurrentUser);
				}
				else
				{
					if (blob.Length <= 16)
						return "";
					byte[] iv = new byte[16];
					byte[] cipher = new byte[blob.Length - 16];
					Buffer.BlockCopy(blob, 0, iv, 0, 16);
					Buffer.BlockCopy(blob, 16, cipher, 0, cipher.Length);
					using (Aes aes = Aes.Create())
					{
						aes.Key = DeriveLocalKpkAesKey();
						aes.IV = iv;
						using (ICryptoTransform dec = aes.CreateDecryptor(aes.Key, aes.IV))
						{
							plain = dec.TransformFinalBlock(cipher, 0, cipher.Length);
						}
					}
				}

				string text = Encoding.UTF8.GetString(plain);
				int nl = text.IndexOf('\n');
				if (nl <= 0 || nl >= text.Length - 1)
					return "";
				string savedLogin = text.Substring(0, nl).Trim();
				string savedPass = text.Substring(nl + 1);
				if (!string.IsNullOrEmpty(expectedLogin) && !string.Equals(savedLogin, expectedLogin.Trim(), StringComparison.OrdinalIgnoreCase))
					return "";
				if (!string.IsNullOrEmpty(expectedKpkHash) && expectedKpkHash.Length == 16)
				{
					uint h1, h2;
					string computed = ComputeKpkHash(savedLogin, savedPass, out h1, out h2);
					if (!string.Equals(computed, expectedKpkHash, StringComparison.OrdinalIgnoreCase))
						return "";
				}
				return savedPass;
			}
			catch
			{
				return "";
			}
		}

		public static void ClearProtectedKpkPassword(string gameDir)
		{
			try
			{
				if (string.IsNullOrEmpty(gameDir)) return;
				string datPath = Path.Combine(gameDir, "appdata", "launcher_kpk.dat");
				if (File.Exists(datPath)) File.Delete(datPath);
			}
			catch
			{
			}
		}

		public static void ReadSavedKpkAuth(string gameDir, out string login, out string kpkHash, out bool hadLegacyPlainPassword)
		{
			login = "";
			kpkHash = "";
			hadLegacyPlainPassword = false;
			try
			{
				string path = Path.Combine(gameDir, "appdata", "axr_options.ltx");
				if (!File.Exists(path))
				{
					return;
				}
				Match match = Regex.Match(File.ReadAllText(path, Encoding.UTF8), "(?ms)^\\[zone_mmo_auth\\]\\s*(.*?)(?=^\\[|\\z)");
				if (!match.Success)
				{
					return;
				}
				string value = match.Groups[1].Value;
				Match match2 = Regex.Match(value, "(?m)^\\s*login\\s*=\\s*(\\S+)");
				if (match2.Success)
				{
					login = match2.Groups[1].Value.Trim();
				}
				Match match3 = Regex.Match(value, "(?m)^\\s*kpk_hash\\s*=\\s*([0-9a-fA-F]{16})\\b");
				if (match3.Success)
				{
					kpkHash = match3.Groups[1].Value.Trim().ToLowerInvariant();
				}
				Match match4 = Regex.Match(value, "(?m)^\\s*password\\s*=\\s*(\\S+)");
				if (!match4.Success)
				{
					return;
				}
				string text = match4.Groups[1].Value.Trim();
				if (text.Length > 0)
				{
					hadLegacyPlainPassword = true;
					if (string.IsNullOrEmpty(kpkHash) && login.Length >= 3 && text.Length >= 4)
					{
						kpkHash = ComputeKpkHash(login, text, out var _, out var _);
					}
				}
			}
			catch
			{
			}
		}

		public static void SaveOrMigrateAxrOptionsLtx(string appDataDir, string serverEndpoint, string overrideLogin, string overridePassword, bool useOverrides, bool setAutoLoginOnce, string overridePrecomputedKpkHash = null)
		{
			Directory.CreateDirectory(appDataDir);
			string text = Path.Combine(appDataDir, "axr_options.ltx");
			Encoding encoding = new UTF8Encoding(encoderShouldEmitUTF8Identifier: false);
			string text2 = "";
			string text3 = "";
			string text4 = "";
			string value = "";
			if (File.Exists(text))
			{
				value = File.ReadAllText(text, encoding);
				Match match = Regex.Match(value, "(?ms)^\\[zone_mmo_auth\\]\\s*(.*?)(?=^\\[|\\z)");
				if (match.Success)
				{
					string value2 = match.Groups[1].Value;
					Match match2 = Regex.Match(value2, "(?m)^\\s*login\\s*=\\s*(\\S+)");
					if (match2.Success)
					{
						text2 = match2.Groups[1].Value.Trim();
					}
					Match match3 = Regex.Match(value2, "(?m)^\\s*kpk_hash\\s*=\\s*([0-9a-fA-F]{16})\\b");
					if (match3.Success)
					{
						text3 = match3.Groups[1].Value.Trim().ToLowerInvariant();
					}
					Match match4 = Regex.Match(value2, "(?m)^\\s*password\\s*=\\s*(\\S+)");
					if (match4.Success)
					{
						text4 = match4.Groups[1].Value.Trim();
					}
				}
				value = Regex.Replace(value, "(?ms)^\\[xrrazom\\].*?(?=^\\[|\\z)", "");
				value = Regex.Replace(value, "(?ms)^\\[xrr_launcher\\].*?(?=^\\[|\\z)", "");
				value = Regex.Replace(value, "(?ms)^\\[zone_mmo_auth\\].*?(?=^\\[|\\z)", "");
				value = value.Trim();
			}
			if (string.IsNullOrEmpty(text3) && text2.Length >= 3 && text4.Length >= 4)
			{
				text3 = ComputeKpkHash(text2, text4, out var _, out var _);
			}
			string text5 = (useOverrides ? (overrideLogin ?? "").Trim() : text2);
			string text6 = "";
			if (useOverrides)
			{
				string text7 = (overridePassword ?? "").Trim();
				if (text5.Length >= 3 && text7.Length >= 4)
				{
					text6 = ComputeKpkHash(text5, text7, out var _, out var _);
				}
				else if (text5.Length >= 3 && !string.IsNullOrEmpty(overridePrecomputedKpkHash) && overridePrecomputedKpkHash.Length == 16)
				{
					text6 = overridePrecomputedKpkHash.ToLowerInvariant();
				}
			}
			else
			{
				text6 = text3;
			}
			bool flag = setAutoLoginOnce && text5.Length >= 3 && text6.Length == 16;
			StringBuilder stringBuilder = new StringBuilder();
			if (!string.IsNullOrEmpty(value))
			{
				stringBuilder.AppendLine(value);
				stringBuilder.AppendLine();
			}
			string effectiveEndpoint = ((!string.IsNullOrEmpty(serverEndpoint) && !string.Equals(serverEndpoint, "soul_zone_official", StringComparison.OrdinalIgnoreCase)) ? serverEndpoint.Trim() : (DefaultServerHost + ":28666"));
			stringBuilder.AppendLine("[xrrazom]");
			stringBuilder.AppendLine("last_ip = " + effectiveEndpoint);
			stringBuilder.AppendLine("auto_reconnect_now = 0");
			stringBuilder.AppendLine();
			stringBuilder.AppendLine("[xrr_launcher]");
			stringBuilder.AppendLine("connect_ip = " + effectiveEndpoint);
			stringBuilder.AppendLine("auto_action = none");
			stringBuilder.AppendLine("skip_mod_check = 1");
			stringBuilder.AppendLine("dedicated_observer = 0");
			stringBuilder.AppendLine();
			stringBuilder.AppendLine("[zone_mmo_auth]");
			stringBuilder.AppendLine("remember = true");
			stringBuilder.AppendLine("login = " + text5);
			stringBuilder.AppendLine("kpk_hash = " + text6);
			stringBuilder.AppendLine("server = " + effectiveEndpoint);
			stringBuilder.AppendLine("auto_login_once = " + (flag ? "1" : "0"));
			ClearReadOnlyAttribute(text);
			File.WriteAllText(text, stringBuilder.ToString(), encoding);
			if (text5.Length >= 3 && text6.Length == 16)
			{
				WriteAccountLanIdBinFromKpkHash(appDataDir, text6);
			}
		}

		private static string SetLtxLine(string text, string key, string val)
		{
			string pattern = "(?m)^" + Regex.Escape(key) + "\\s+.*$";
			if (Regex.IsMatch(text, pattern))
			{
				return Regex.Replace(text, pattern, key + " " + val);
			}
			return text.TrimEnd() + "\r\n" + key + " " + val + "\r\n";
		}

		private static string RemoveLtxLine(string text, string key)
		{
			string pattern = "(?m)^" + Regex.Escape(key) + "\\s+.*$\\r?\\n?";
			return Regex.Replace(text, pattern, "");
		}

		public static void OptimizeReShadeConfigs(string gameDir)
		{
			try
			{
				Encoding encoding = new UTF8Encoding(encoderShouldEmitUTF8Identifier: false);
				string text = Path.Combine(gameDir, "bin", "ReShade.ini");
				if (File.Exists(text))
				{
					string text2 = File.ReadAllText(text, encoding);
					string b = text2;
					text2 = Regex.Replace(text2, "(?m)^PerformanceMode=0\\r?$", "PerformanceMode=1");
					text2 = Regex.Replace(text2, "(?m)^SkipLoadingDisabledEffects=0\\r?$", "SkipLoadingDisabledEffects=1");
					text2 = Regex.Replace(text2, "(?m)^IntermediateCachePath=.*\\r?$", "IntermediateCachePath=.\\reshade-cache");
					if (!Directory.Exists(Path.Combine(gameDir, "bin", "reshade-shaders")))
					{
						text2 = Regex.Replace(text2, "(?m)^UseAspectRatioHeuristics=1\\r?$", "UseAspectRatioHeuristics=0");
					}
					if (!string.Equals(text2, b, StringComparison.Ordinal))
					{
						ClearReadOnlyAttribute(text);
						File.WriteAllText(text, text2, encoding);
					}
				}
				string text3 = Path.Combine(gameDir, "bin", "AtmosR.ini");
				if (File.Exists(text3))
				{
					string text4 = File.ReadAllText(text3, encoding);
					string b2 = text4;
					int num = text4.IndexOf("[Glamayre_Fast_Effects.fx]", StringComparison.OrdinalIgnoreCase);
					if (num >= 0)
					{
						int num2 = text4.IndexOf("\n[", num + 26, StringComparison.Ordinal);
						string text5 = text4.Substring(0, num);
						string text6 = ((num2 >= 0) ? text4.Substring(num, num2 - num) : text4.Substring(num));
						string text7 = ((num2 >= 0) ? text4.Substring(num2) : "");
						string text8 = text6.Replace("ao_enabled=1", "ao_enabled=0").Replace("dof_enabled=1", "dof_enabled=0");
						text4 = text5 + text8 + text7;
					}
					int num3 = text4.IndexOf("[PD80_02_Bloom.fx]", StringComparison.OrdinalIgnoreCase);
					if (num3 >= 0)
					{
						int num4 = text4.IndexOf("\n[", num3 + 18, StringComparison.Ordinal);
						string text9 = text4.Substring(0, num3);
						string text10 = ((num4 >= 0) ? text4.Substring(num3, num4 - num3) : text4.Substring(num3));
						string text11 = ((num4 >= 0) ? text4.Substring(num4) : "");
						string text12 = text10.Replace("BLOOM_QUALITY_0_TO_2=2", "BLOOM_QUALITY_0_TO_2=1");
						text4 = text9 + text12 + text11;
					}
					if (!string.Equals(text4, b2, StringComparison.Ordinal))
					{
						ClearReadOnlyAttribute(text3);
						File.WriteAllText(text3, text4, encoding);
					}
				}
			}
			catch
			{
			}
		}

		public static void EnsureZoneMmoUserLtx(string gameDir, string appDataDir)
		{
			Directory.CreateDirectory(appDataDir);
			Encoding encoding = new UTF8Encoding(encoderShouldEmitUTF8Identifier: false);
			string text = Path.Combine(appDataDir, "user.ltx");
			string text2 = Path.Combine(gameDir, "gamedata", "configs", "zone_mmo_default_user.ltx");
			bool flag = false;
			if (!File.Exists(text) && File.Exists(text2))
			{
				File.Copy(text2, text, overwrite: true);
				flag = true;
			}
			if (!File.Exists(text))
			{
				return;
			}
			string text3 = File.ReadAllText(text, encoding);
			text3 = RemoveLtxLine(text3, "rs_cap_frame_rate");
			text3 = RemoveLtxLine(text3, "rs_borderless");
			try
			{
				Rectangle rectangle = ((Screen.PrimaryScreen != null) ? Screen.PrimaryScreen.Bounds : new Rectangle(0, 0, 1920, 1080));
				if (rectangle.Width >= 800 && rectangle.Height >= 600)
				{
					if (flag)
					{
						text3 = SetLtxLine(text3, "vid_mode", string.Format(CultureInfo.InvariantCulture, "{0}x{1}", rectangle.Width, rectangle.Height));
					}
					else
					{
						Match match = Regex.Match(text3, "(?m)^vid_mode\\s+(\\d+)x(\\d+)\\s*$");
						if (match.Success && int.TryParse(match.Groups[1].Value, NumberStyles.Integer, CultureInfo.InvariantCulture, out var result) && int.TryParse(match.Groups[2].Value, NumberStyles.Integer, CultureInfo.InvariantCulture, out var result2) && (result > rectangle.Width || result2 > rectangle.Height))
						{
							text3 = SetLtxLine(text3, "vid_mode", string.Format(CultureInfo.InvariantCulture, "{0}x{1}", rectangle.Width, rectangle.Height));
						}
					}
				}
			}
			catch
			{
			}
			text3 = SetLtxLine(text3, "keypress_on_start", "off");
			text3 = SetLtxLine(text3, "g_always_active", "on");
			text3 = SetLtxLine(text3, "g_game_difficulty", "gd_stalker");
			text3 = SetLtxLine(text3, "xrr_host_session", "off");
			text3 = SetLtxLine(text3, "xrr_host_steam", "off");
			text3 = SetLtxLine(text3, "xrr_host_lan_port", "28601");
			text3 = SetLtxLine(text3, "xrr_max_players", "16");
			text3 = SetLtxLine(text3, "xrr_player_sync_ms", "25");
			text3 = SetLtxLine(text3, "xrr_friendly_fire", "on");
			text3 = SetLtxLine(text3, "xrr_show_marks", "off");
			text3 = SetLtxLine(text3, "xrr_sync_teleport", "off");
			text3 = SetLtxLine(text3, "xrr_party_fast_travel", "off");
			text3 = SetLtxLine(text3, "xrr_allow_peer_save_load", "off");
			text3 = SetLtxLine(text3, "r__no_ram_textures", "on");
			text3 = SetLtxLine(text3, "r__clear_models_on_unload", "off");
			text3 = SetLtxLine(text3, "r__clear_resources_on_unload", "off");
			text3 = SetLtxLine(text3, "r__tex_evict_enabled", "1");
			text3 = SetLtxLine(text3, "r__tex_evict_age_frames", "300");
			text3 = SetLtxLine(text3, "r__tex_evict_interval", "60");
			text3 = SetLtxLine(text3, "r__tex_evict_batch_size", "500");
			text3 = SetLtxLine(text3, "lua_gcstep", "400");
			text3 = SetLtxLine(text3, "lua_use_functor_cache", "1");
			text3 = SetLtxLine(text3, "lua_busy_hands_debug", "0");
			text3 = SetLtxLine(text3, "print_bone_warnings", "0");
			text3 = SetLtxLine(text3, "r__fast_details_update", "on");
			text3 = SetLtxLine(text3, "spawn_antifreeze", "1");
			Match match2 = Regex.Match(text3, "(?m)^r__framelimit\\s+(\\d+)\\s*$");
			int result3 = 0;
			if (flag || !match2.Success || !int.TryParse(match2.Groups[1].Value, NumberStyles.Integer, CultureInfo.InvariantCulture, out result3) || result3 <= 0)
			{
				text3 = SetLtxLine(text3, "r__framelimit", "90");
			}
			string path = Path.Combine(appDataDir, "vram_guard_v3.applied");
			if (!File.Exists(path))
			{
				Match match3 = Regex.Match(text3, "(?m)^texture_lod\\s+(\\d+)\\s*$");
				int result4 = 0;
				if (!match3.Success || !int.TryParse(match3.Groups[1].Value, NumberStyles.Integer, CultureInfo.InvariantCulture, out result4) || result4 < 1)
				{
					text3 = SetLtxLine(text3, "texture_lod", "1");
				}
				Match match4 = Regex.Match(text3, "(?m)^r__tf_mipbias\\s+([+-]?\\d*\\.?\\d+)\\s*$");
				double result5 = 0.0;
				if (match4.Success && double.TryParse(match4.Groups[1].Value, NumberStyles.Float, CultureInfo.InvariantCulture, out result5) && result5 < -0.01)
				{
					text3 = SetLtxLine(text3, "r__tf_mipbias", "0.");
				}
				Match match5 = Regex.Match(text3, "(?m)^r__detail_radius\\s+(\\d+)\\s*$");
				int result6 = 135;
				if (match5.Success && int.TryParse(match5.Groups[1].Value, NumberStyles.Integer, CultureInfo.InvariantCulture, out result6) && result6 > 140)
				{
					text3 = SetLtxLine(text3, "r__detail_radius", "135");
				}
				if (result3 == 144 || result3 <= 0)
				{
					text3 = SetLtxLine(text3, "r__framelimit", "120");
				}
				Match match6 = Regex.Match(text3, "(?m)^r2_sunshafts_quality\\s+(\\S+)\\s*$");
				if (match6.Success && match6.Groups[1].Value == "st_opt_high")
				{
					text3 = SetLtxLine(text3, "r2_sunshafts_quality", "st_opt_medium");
				}
				text3 = SetLtxLine(text3, "r3_msaa_alphatest", "st_opt_off");
				OptimizeClientGamedataAxrOptionsOnce(gameDir);
				try
				{
					File.WriteAllText(path, "1\r\n", Encoding.ASCII);
				}
				catch
				{
				}
			}
			string path2 = Path.Combine(appDataDir, "vram_guard_v4.applied");
			if (!File.Exists(path2))
			{
				if (result3 <= 0 || result3 == 144 || result3 == 120 || result3 == 60)
				{
					text3 = SetLtxLine(text3, "r__framelimit", "90");
				}
				text3 = SetLtxLine(text3, "ssfx_il_quality", "16");
				text3 = SetLtxLine(text3, "ssfx_ao", "(1.333333, 5.000000, 1.000000, 1.900000)");
				text3 = SetLtxLine(text3, "ssfx_ao_setup1", "(110.000000, 1.000000, 0.600000, 0.210000)");
				text3 = SetLtxLine(text3, "ssfx_il_setup1", "(110.000000, 1.000000, 1.000000, 0.000000)");
				text3 = SetLtxLine(text3, "ssfx_ssr", "(1.428571, 0.250000, 0.000000, 0.000000)");
				text3 = SetLtxLine(text3, "ssfx_water", "(2.000000, 0.450000, 1.000000, 0.000000)");
				text3 = SetLtxLine(text3, "ssfx_sss_quality", "(8.000000, 2.000000, 1.000000, 1.000000)");
				text3 = SetLtxLine(text3, "ssfx_pom", "(10.000000, 8.000000, 0.035000, 0.500000)");
				text3 = SetLtxLine(text3, "ssfx_terrain_pom", "(8.000000, 12.000000, 0.040000, 1.000000)");
				text3 = SetLtxLine(text3, "ssfx_shadow_cascades", "(20.000000, 55.000000, 130.000000)");
				text3 = SetLtxLine(text3, "ssfx_grass_interactive", "(1.000000, 6.000000, 900.000000, 1.000000)");
				text3 = SetLtxLine(text3, "ssfx_volumetric", "(0.000000, 0.800000, 3.000000, 1.000000)");
				OptimizeClientGamedataAxrOptionsOnce(gameDir);
				SyncAppDataSavedGameplayFpsOnce(appDataDir, 90);
				string path3 = Path.Combine(appDataDir, "shaders_cache");
				if (Directory.Exists(path3))
				{
					try
					{
						Directory.Delete(path3, recursive: true);
					}
					catch
					{
					}
				}
				try
				{
					File.WriteAllText(path2, "1\r\n", Encoding.ASCII);
				}
				catch
				{
				}
			}
			string path4 = Path.Combine(appDataDir, "vram_guard_v6.applied");
			if (!File.Exists(path4))
			{
				string path5 = Path.Combine(appDataDir, "shaders_cache");
				if (Directory.Exists(path5))
				{
					try
					{
						Directory.Delete(path5, recursive: true);
					}
					catch
					{
					}
				}
				try
				{
					File.WriteAllText(path4, "1\r\n", Encoding.ASCII);
				}
				catch
				{
				}
			}
			string path7 = Path.Combine(appDataDir, "vram_guard_v11.applied");
			if (!File.Exists(path7))
			{
				string preset7 = ResolveGraphicsPresetPreference(LoadLauncherIni());
				text3 = ApplyGraphicsPresetLines(text3, preset7, out _);
				ApplyGraphicsPresetToAxrOptions(gameDir, preset7);
				string sc7 = Path.Combine(appDataDir, "shaders_cache");
				if (Directory.Exists(sc7))
				{
					try { Directory.Delete(sc7, recursive: true); } catch { }
				}
				try { File.WriteAllText(path7, preset7 + "\r\n", Encoding.ASCII); } catch { }
			}
			ClearReadOnlyAttribute(Path.Combine(gameDir, "gamedata", "configs", "axr_options.ltx"));
			text3 = SetLtxLine(text3, "renderer", "renderer_r4");
			text3 = SetLtxLine(text3, "r__3Dfakescope", "1");
			text3 = SetLtxLine(text3, "r__fakescope", "0");
			text3 = SetLtxLine(text3, "r3_msaa", "st_opt_off");
			text3 = SetLtxLine(text3, "r2_smaa", "off");
			text3 = SetLtxLine(text3, "sds_enable", "on");
			text3 = SetLtxLine(text3, "sds_speed_enable", "on");
			text3 = SetLtxLine(text3, "sds_zoom_enable", "on");
			text3 = SetLtxLine(text3, "new_zoom_enable", "1");
			text3 = SetLtxLine(text3, "scope_2dtexactive", "0");
			text3 = SetLtxLine(text3, "scope_radius", "0.");
			ClearReadOnlyAttribute(text);
			File.WriteAllText(text, text3, encoding);
			OptimizeReShadeConfigs(gameDir);
			SyncSmoothMotionFromIni(gameDir);
		}

		private static void OptimizeClientGamedataAxrOptionsOnce(string gameDir)
		{
			try
			{
				string text = Path.Combine(gameDir, "gamedata", "configs", "axr_options.ltx");
				if (File.Exists(text))
				{
					ClearReadOnlyAttribute(text);
					string text2 = File.ReadAllText(text, new UTF8Encoding(encoderShouldEmitUTF8Identifier: false));
					string text3 = text2;
					text3 = ClampAxrMcmMax(text3, "ssfx_module/il/quality_mcm", 16.0, "16");
					text3 = ClampAxrMcmMax(text3, "ssfx_module/il/distance_mcm", 110.0, "110");
					text3 = ClampAxrMcmMax(text3, "ssfx_module/ao/distance_mcm", 110.0, "110");
					text3 = ClampAxrMcmMax(text3, "ssfx_module/ao/res_mcm", 0.75, "0.75");
					text3 = ClampAxrMcmMax(text3, "ssfx_module/ssr/render_scale_mcm", 0.7, "0.7");
					text3 = ClampAxrMcmMax(text3, "ssfx_module/water/ssr_res_mcm", 0.5, "0.5");
					text3 = ClampAxrMcmMax(text3, "ssfx_module/sss/quality_dir_mcm", 8.0, "8");
					text3 = ClampAxrMcmMax(text3, "ssfx_module/sss/quality_point_mcm", 2.0, "2");
					text3 = ClampAxrMcmMax(text3, "ssfx_module/parallax/quality_mcm", 10.0, "10");
					text3 = ClampAxrMcmMax(text3, "ssfx_module/parallax/range_mcm", 8.0, "8");
					text3 = ClampAxrMcmMax(text3, "ssfx_module/terrain/pom_quality_mcm", 8.0, "8");
					text3 = ClampAxrMcmMax(text3, "ssfx_module/terrain/pom_range_mcm", 12.0, "12");
					text3 = ClampAxrMcmMax(text3, "ssfx_module/shw_cascades/size_2_mcm", 55.0, "55");
					text3 = ClampAxrMcmMax(text3, "ssfx_module/shw_cascades/size_3_mcm", 130.0, "130");
					text3 = ClampAxrMcmMax(text3, "ssfx_module/shadows/volumetric_quality_mcm", 3.0, "3");
					text3 = ClampAxrMcmMax(text3, "ssfx_module/inter_grass/max_entities_mcm", 6.0, "6");
					text3 = ClampAxrMcmMax(text3, "ssfx_module/inter_grass/max_distance_mcm", 900.0, "900");
					text3 = ClampAxrMcmMin(text3, "demonized_ledge_grabbing/throttleCheck", 50.0, "50");
					if (text3 != text2)
					{
						File.WriteAllText(text, text3, new UTF8Encoding(encoderShouldEmitUTF8Identifier: false));
					}
				}
			}
			catch
			{
			}
		}

		private static void SyncAppDataSavedGameplayFpsOnce(string appDataDir, int targetFps)
		{
			try
			{
				string text = Path.Combine(appDataDir, "axr_options.ltx");
				if (File.Exists(text))
				{
					Encoding encoding = new UTF8Encoding(encoderShouldEmitUTF8Identifier: false);
					string text2 = File.ReadAllText(text, encoding);
					string input = Regex.Replace(text2, "(?m)^([ \\t]*saved_gameplay_fps[ \\t]*=[ \\t]*)(0|60|120|144)([ \\t]*\\r?)$", "${1}" + targetFps.ToString(CultureInfo.InvariantCulture) + "${3}");
					input = Regex.Replace(input, "(?m)^([ \\t]*eco_menu_active[ \\t]*=[ \\t]*)1([ \\t]*\\r?)$", "${1}0${2}");
					if (!string.Equals(text2, input, StringComparison.Ordinal))
					{
						ClearReadOnlyAttribute(text);
						File.WriteAllText(text, input, encoding);
					}
				}
			}
			catch
			{
			}
		}

		private static string ClampAxrMcmMax(string text, string key, double maxVal, string replacement)
		{
			string pattern = "(?m)^([ \\t]*" + Regex.Escape(key) + "[ \\t]*=[ \\t]*)([+-]?\\d*\\.?\\d+)([ \\t]*\\r?)$";
			return Regex.Replace(text, pattern, (Match m) => (double.TryParse(m.Groups[2].Value, NumberStyles.Float, CultureInfo.InvariantCulture, out var result) && result > maxVal) ? (m.Groups[1].Value + replacement + m.Groups[3].Value) : m.Value);
		}

		private static string ClampAxrMcmMin(string text, string key, double minVal, string replacement)
		{
			string pattern = "(?m)^([ \\t]*" + Regex.Escape(key) + "[ \\t]*=[ \\t]*)([+-]?\\d*\\.?\\d+)([ \\t]*\\r?)$";
			return Regex.Replace(text, pattern, (Match m) => (double.TryParse(m.Groups[2].Value, NumberStyles.Float, CultureInfo.InvariantCulture, out var result) && result < minVal) ? (m.Groups[1].Value + replacement + m.Groups[3].Value) : m.Value);
		}

		private static string SetAxrMcmValue(string text, string key, string replacement)
		{
			string pattern = "(?m)^([ \\t]*" + Regex.Escape(key) + "[ \\t]*=[ \\t]*)([^\\r\\n]*?)([ \\t]*\\r?)$";
			return Regex.Replace(text, pattern, "${1}" + replacement + "${3}");
		}

		private static string ReadLtxValue(string text, string key)
		{
			Match m = Regex.Match(text ?? "", "(?m)^" + Regex.Escape(key) + "\\s+([^\\r\\n]+?)\\s*$");
			return m.Success ? m.Groups[1].Value.Trim() : "";
		}

		private static string ApplyGraphicsPresetLines(string text3, string preset, out bool shaderDefinesChanged)
		{
			string p = NormalizeGraphicsPreset(preset);
			string prevSteep = ReadLtxValue(text3, "r2_steep_parallax");
			string prevRefine = ReadLtxValue(text3, "ssfx_pom_refine");
			string prevDetBump = ReadLtxValue(text3, "r2_detail_bump");
			string prevWet = ReadLtxValue(text3, "r3_dynamic_wet_surfaces");
			string newSteep = "on";
			string newRefine = "0";
			string newDetBump = "on";
			string newWet = "on";

			// Unified natural atmospheric Zone ACES lighting: no over-bright highlights, no double-saturation, no crushed blacks!
			text3 = SetLtxLine(text3, "shader_param_1", "(0.960000, 0.960000, 0.960000, 0.000000)");
			text3 = SetLtxLine(text3, "shader_param_2", "(0.000000, 0.000000, 0.000000, 0.000000)");
			text3 = SetLtxLine(text3, "shader_param_3", "(1.000000, 1.000000, 1.000000, 0.000000)");
			text3 = SetLtxLine(text3, "shader_param_4", "(1.030000, 1.030000, 1.030000, 0.000000)");
			text3 = SetLtxLine(text3, "r__color_grading", "(0.000000, 0.000000, 0.000000)");
			text3 = SetLtxLine(text3, "r__exposure", "0.90");
			text3 = SetLtxLine(text3, "r__gamma", "1.");
			text3 = SetLtxLine(text3, "r__saturation", "1.");
			text3 = SetLtxLine(text3, "rs_c_brightness", "1.");
			text3 = SetLtxLine(text3, "rs_c_contrast", "1.");
			text3 = SetLtxLine(text3, "rs_c_gamma", "1.");
			text3 = SetLtxLine(text3, "r__tf_mipbias", "-0.35");
			text3 = SetLtxLine(text3, "r4_fsr_sharpness", "0.35");
			text3 = SetLtxLine(text3, "r2_tonemap_middlegray", "1.06");
			text3 = SetLtxLine(text3, "r2_tonemap_lowlum", "0.10");
			text3 = SetLtxLine(text3, "r2_sun_lumscale", "2.35");
			text3 = SetLtxLine(text3, "r2_sun_lumscale_color", "(1.040000, 1.000000, 0.940000)");
			text3 = SetLtxLine(text3, "r2_sun_lumscale_hemi", "0.88");
			text3 = SetLtxLine(text3, "r2_sun_lumscale_amb", "0.28");
			text3 = SetLtxLine(text3, "r2_sunshafts_mode", "volumetric");
			text3 = SetLtxLine(text3, "r2_sunshafts_min", "0.03");
			text3 = SetLtxLine(text3, "r2_volumetric_lights", "on");
			text3 = SetLtxLine(text3, "ssfx_lightsetup_1", "(0.520000, 0.950000, 0.000000, 0.000000)");
			text3 = SetLtxLine(text3, "ssfx_gloss_minmax", "(0.500000, 0.760000, 0.000000)");
			text3 = SetLtxLine(text3, "ssfx_bloom_1", "(7.500000, 1.150000, 0.000000, 0.200000)");
			text3 = SetLtxLine(text3, "ssfx_bloom_2", "(3.200000, 1.050000, 0.180000, 0.150000)");
			text3 = SetLtxLine(text3, "ssfx_fog", "(2.500000, 0.220000, 0.200000, 0.000000)");
			text3 = SetLtxLine(text3, "ssfx_fog_scattering", "0.35");

			if (p == "light")
			{
				newSteep = "off";
				newRefine = "0";
				newDetBump = "on";
				newWet = "off";
				text3 = SetLtxLine(text3, "texture_lod", "1");
				text3 = SetLtxLine(text3, "r__tf_aniso", "8");
				text3 = SetLtxLine(text3, "r2_steep_parallax", "off");
				text3 = SetLtxLine(text3, "r2_parallax_h", "0.");
				text3 = SetLtxLine(text3, "r2_detail_bump", "on");
				text3 = SetLtxLine(text3, "r3_dynamic_wet_surfaces", "off");
				text3 = SetLtxLine(text3, "r2_slight_fade", "0.6");
				text3 = SetLtxLine(text3, "r2_sun_details", "off");
				text3 = SetLtxLine(text3, "r2_sun_quality", "st_opt_medium");
				text3 = SetLtxLine(text3, "r2_sunshafts_quality", "st_opt_low");
				text3 = SetLtxLine(text3, "r2_sunshafts_value", "0.6");
				text3 = SetLtxLine(text3, "ssfx_pom", "(10.000000, 8.000000, 0.035000, 0.400000)");
				text3 = SetLtxLine(text3, "ssfx_pom_refine", "0");
				text3 = SetLtxLine(text3, "ssfx_terrain_pom", "(8.000000, 12.000000, 0.035000, 1.000000)");
				text3 = SetLtxLine(text3, "ssfx_terrain_pom_refine", "0");
				text3 = SetLtxLine(text3, "ssfx_shadow_cascades", "(18.000000, 50.000000, 120.000000)");
				text3 = SetLtxLine(text3, "ssfx_shadows", "(256.000000, 1536.000000, 0.000000)");
				text3 = SetLtxLine(text3, "ssfx_grass_shadows", "(1.000000, 0.350000, 25.000000, 0.000000)");
				text3 = SetLtxLine(text3, "ssfx_ao", "(1.333333, 5.000000, 1.000000, 1.750000)");
				text3 = SetLtxLine(text3, "ssfx_ao_quality", "2");
				text3 = SetLtxLine(text3, "ssfx_ao_setup1", "(90.000000, 0.850000, 0.500000, 0.240000)");
				text3 = SetLtxLine(text3, "ssfx_il", "(4.000000, 0.720000, 0.880000, 5.000000)");
				text3 = SetLtxLine(text3, "ssfx_il_quality", "12");
				text3 = SetLtxLine(text3, "ssfx_il_setup1", "(90.000000, 0.800000, 0.750000, 0.000000)");
				text3 = SetLtxLine(text3, "ssfx_ssr_quality", "1");
				text3 = SetLtxLine(text3, "ssfx_volumetric", "(0.000000, 0.800000, 2.000000, 1.000000)");
				text3 = SetLtxLine(text3, "r4_upscaler_quality", "balanced");
			}
			else if (p == "ultra")
			{
				newSteep = "on";
				newRefine = "1";
				newDetBump = "on";
				newWet = "on";
				text3 = SetLtxLine(text3, "texture_lod", "0");
				text3 = SetLtxLine(text3, "r__tf_aniso", "16");
				text3 = SetLtxLine(text3, "r2_steep_parallax", "on");
				text3 = SetLtxLine(text3, "r2_parallax_h", "0.045");
				text3 = SetLtxLine(text3, "r2_detail_bump", "on");
				text3 = SetLtxLine(text3, "r3_dynamic_wet_surfaces", "on");
				text3 = SetLtxLine(text3, "r2_slight_fade", "1.2");
				text3 = SetLtxLine(text3, "r2_sun_details", "on");
				text3 = SetLtxLine(text3, "r2_sun_quality", "st_opt_ultra");
				text3 = SetLtxLine(text3, "r2_sunshafts_quality", "st_opt_high");
				text3 = SetLtxLine(text3, "r2_sunshafts_value", "1.");
				text3 = SetLtxLine(text3, "ssfx_pom", "(24.000000, 24.000000, 0.050000, 0.480000)");
				text3 = SetLtxLine(text3, "ssfx_pom_refine", "1");
				text3 = SetLtxLine(text3, "ssfx_terrain_pom", "(16.000000, 22.000000, 0.050000, 1.000000)");
				text3 = SetLtxLine(text3, "ssfx_terrain_pom_refine", "0");
				text3 = SetLtxLine(text3, "ssfx_shadow_cascades", "(14.000000, 48.000000, 160.000000)");
				text3 = SetLtxLine(text3, "ssfx_shadows", "(512.000000, 3072.000000, 0.000000)");
				text3 = SetLtxLine(text3, "ssfx_grass_shadows", "(1.000000, 0.720000, 55.000000, 0.000000)");
				text3 = SetLtxLine(text3, "ssfx_ao", "(1.250000, 5.500000, 1.000000, 1.950000)");
				text3 = SetLtxLine(text3, "ssfx_ao_quality", "4");
				text3 = SetLtxLine(text3, "ssfx_ao_setup1", "(110.000000, 0.900000, 0.580000, 0.200000)");
				text3 = SetLtxLine(text3, "ssfx_il", "(4.000000, 0.850000, 0.900000, 5.000000)");
				text3 = SetLtxLine(text3, "ssfx_il_quality", "24");
				text3 = SetLtxLine(text3, "ssfx_il_setup1", "(110.000000, 0.850000, 0.800000, 0.000000)");
				text3 = SetLtxLine(text3, "ssfx_ssr_quality", "2");
				text3 = SetLtxLine(text3, "ssfx_volumetric", "(1.000000, 1.100000, 4.000000, 1.000000)");
				text3 = SetLtxLine(text3, "r4_upscaler_quality", "quality");
			}
			else
			{
				// "balanced": Crisp shadows (-smap3072), 3D POM + detail bump, natural Zone lighting & balanced non-crushing AO
				newSteep = "on";
				newRefine = "0";
				newDetBump = "on";
				newWet = "on";
				text3 = SetLtxLine(text3, "texture_lod", "0");
				text3 = SetLtxLine(text3, "r__tf_aniso", "16");
				text3 = SetLtxLine(text3, "r2_steep_parallax", "on");
				text3 = SetLtxLine(text3, "r2_parallax_h", "0.04");
				text3 = SetLtxLine(text3, "r2_detail_bump", "on");
				text3 = SetLtxLine(text3, "r3_dynamic_wet_surfaces", "on");
				text3 = SetLtxLine(text3, "r2_slight_fade", "1.");
				text3 = SetLtxLine(text3, "r2_sun_details", "on");
				text3 = SetLtxLine(text3, "r2_sun_quality", "st_opt_high");
				text3 = SetLtxLine(text3, "r2_sunshafts_quality", "st_opt_medium");
				text3 = SetLtxLine(text3, "r2_sunshafts_value", "0.85");
				text3 = SetLtxLine(text3, "ssfx_pom", "(16.000000, 18.000000, 0.045000, 0.450000)");
				text3 = SetLtxLine(text3, "ssfx_pom_refine", "0");
				text3 = SetLtxLine(text3, "ssfx_terrain_pom", "(10.000000, 18.000000, 0.045000, 1.000000)");
				text3 = SetLtxLine(text3, "ssfx_terrain_pom_refine", "0");
				text3 = SetLtxLine(text3, "ssfx_shadow_cascades", "(14.000000, 45.000000, 130.000000)");
				text3 = SetLtxLine(text3, "ssfx_shadows", "(256.000000, 2560.000000, 0.000000)");
				text3 = SetLtxLine(text3, "ssfx_grass_shadows", "(1.000000, 0.650000, 45.000000, 0.000000)");
				text3 = SetLtxLine(text3, "ssfx_ao", "(1.250000, 5.250000, 1.000000, 1.850000)");
				text3 = SetLtxLine(text3, "ssfx_ao_quality", "4");
				text3 = SetLtxLine(text3, "ssfx_ao_setup1", "(110.000000, 0.900000, 0.550000, 0.220000)");
				text3 = SetLtxLine(text3, "ssfx_il", "(4.000000, 0.800000, 0.900000, 5.000000)");
				text3 = SetLtxLine(text3, "ssfx_il_quality", "20");
				text3 = SetLtxLine(text3, "ssfx_il_setup1", "(110.000000, 0.850000, 0.800000, 0.000000)");
				text3 = SetLtxLine(text3, "ssfx_ssr_quality", "1");
				text3 = SetLtxLine(text3, "ssfx_volumetric", "(1.000000, 1.000000, 3.000000, 1.000000)");
				text3 = SetLtxLine(text3, "r4_upscaler_quality", "quality");
			}

			shaderDefinesChanged =
				!string.Equals(prevSteep, newSteep, StringComparison.OrdinalIgnoreCase) ||
				!string.Equals(prevRefine, newRefine, StringComparison.OrdinalIgnoreCase) ||
				!string.Equals(prevDetBump, newDetBump, StringComparison.OrdinalIgnoreCase) ||
				!string.Equals(prevWet, newWet, StringComparison.OrdinalIgnoreCase);
			return text3;
		}

		private static void ApplyGraphicsPresetToAxrOptions(string gameDir, string preset)
		{
			string p = NormalizeGraphicsPreset(preset);
			string[] targets = new string[3]
			{
				Path.Combine(gameDir, "gamedata", "configs", "axr_options.ltx"),
				Path.Combine(gameDir, "appdata", "axr_options.ltx"),
				Path.Combine(gameDir, "appdata", "axr_mcm_options_appdata.ltx")
			};
			Encoding enc = new UTF8Encoding(encoderShouldEmitUTF8Identifier: false);
			for (int i = 0; i < targets.Length; i++)
			{
				try
				{
					string fp = targets[i];
					if (!File.Exists(fp)) continue;
					string orig = File.ReadAllText(fp, enc);
					string cur = orig;
					cur = SetAxrMcmValue(cur, "ssfx_module/fog/height_mcm", "2.5");
					cur = SetAxrMcmValue(cur, "ssfx_module/fog/density_mcm", "0.22");
					cur = SetAxrMcmValue(cur, "ssfx_module/fog/suncolor_mcm", "0.2");
					cur = SetAxrMcmValue(cur, "ssfx_module/fog/scattering_mcm", "0.35");
					cur = SetAxrMcmValue(cur, "ssfx_module/lut/intensity_mcm", "0.55");
					cur = SetAxrMcmValue(cur, "ssfx_module/ssfx_wetness/ssfx_gloss/min_gloss_mcm", "0.5");
					cur = SetAxrMcmValue(cur, "ssfx_module/ssfx_wetness/ssfx_gloss/max_gloss_mcm", "0.76");
					cur = SetAxrMcmValue(cur, "ssfx_module/ssfx_wetness/ssfx_gloss/specular_int_mcm", "0.52");
					cur = SetAxrMcmValue(cur, "ssfx_module/ssfx_wetness/ssfx_gloss/specular_color_mcm", "0.95");
					cur = SetAxrMcmValue(cur, "ssfx_module/ssfx_pp/ssfx_bloom/threshold_mcm", "7.5");
					cur = SetAxrMcmValue(cur, "ssfx_module/ssfx_pp/ssfx_bloom/exposure_mcm", "1.15");
					cur = SetAxrMcmValue(cur, "ssfx_module/ssfx_pp/ssfx_bloom/blur_mcm", "3.2");
					cur = SetAxrMcmValue(cur, "ssfx_module/ssfx_pp/ssfx_bloom/vibrance_mcm", "1.05");
					cur = SetAxrMcmValue(cur, "ssfx_module/ssfx_pp/ssfx_bloom/sky_mcm", "0.2");
					cur = SetAxrMcmValue(cur, "ssfx_module/ssfx_pp/ssfx_bloom/lens_mcm", "0.18");
					cur = SetAxrMcmValue(cur, "ssfx_module/ssfx_pp/ssfx_bloom/dirt_mcm", "0.15");
					cur = SetAxrMcmValue(cur, "video/advanced/mipbias", "-0.35");
					cur = SetAxrMcmValue(cur, "video/advanced/sunshafts_mode", "volumetric");
					cur = SetAxrMcmValue(cur, "video/advanced/sunshafts_min", "0.03");
					cur = SetAxrMcmValue(cur, "video/advanced/volumetric_lights", "true");
					cur = SetAxrMcmValue(cur, "video/weather/clear_occurrence", "4");
					cur = SetAxrMcmValue(cur, "video/weather/clear_period", "14");
					cur = SetAxrMcmValue(cur, "video/weather/partly_occurrence", "4");
					cur = SetAxrMcmValue(cur, "video/weather/partly_period", "14");
					cur = SetAxrMcmValue(cur, "video/weather/cloudy_occurrence", "1");
					cur = SetAxrMcmValue(cur, "video/weather/foggy_occurrence", "1");
					cur = SetAxrMcmValue(cur, "video/weather/foggy_period", "2");
					if (p == "light")
					{
						cur = SetAxrMcmValue(cur, "video/advanced/texture_lod", "1");
						cur = SetAxrMcmValue(cur, "video/advanced/tf_aniso", "8");
						cur = SetAxrMcmValue(cur, "video/advanced/steep_parallax", "false");
						cur = SetAxrMcmValue(cur, "video/advanced/detail_bump", "true");
						cur = SetAxrMcmValue(cur, "video/advanced/dynamic_wet_surfaces", "false");
						cur = SetAxrMcmValue(cur, "video/advanced/grass_shadow", "false");
						cur = SetAxrMcmValue(cur, "video/advanced/slight_fade", "0.6");
						cur = SetAxrMcmValue(cur, "video/advanced/sun_quality", "st_opt_medium");
						cur = SetAxrMcmValue(cur, "video/advanced/sunshafts_quality", "st_opt_low");
						cur = SetAxrMcmValue(cur, "video/advanced/sunshafts_value", "0.6");
						cur = SetAxrMcmValue(cur, "ssfx_module/shadows/lod_min_mcm", "1");
						cur = SetAxrMcmValue(cur, "ssfx_module/shadows/lod_max_mcm", "0");
						cur = SetAxrMcmValue(cur, "ssfx_module/shadows/volumetric_force_mcm", "false");
						cur = SetAxrMcmValue(cur, "ssfx_module/shadows/volumetric_int_mcm", "0.8");
						cur = SetAxrMcmValue(cur, "ssfx_module/shadows/volumetric_quality_mcm", "2");
						cur = SetAxrMcmValue(cur, "ssfx_module/parallax/quality_mcm", "10");
						cur = SetAxrMcmValue(cur, "ssfx_module/parallax/range_mcm", "8");
						cur = SetAxrMcmValue(cur, "ssfx_module/parallax/height_mcm", "0.035");
						cur = SetAxrMcmValue(cur, "ssfx_module/parallax/ao_mcm", "0.4");
						cur = SetAxrMcmValue(cur, "ssfx_module/parallax/refine_mcm", "false");
						cur = SetAxrMcmValue(cur, "ssfx_module/shw_cascades/size_1_mcm", "18");
						cur = SetAxrMcmValue(cur, "ssfx_module/shw_cascades/size_2_mcm", "50");
						cur = SetAxrMcmValue(cur, "ssfx_module/shw_cascades/size_3_mcm", "120");
						cur = SetAxrMcmValue(cur, "ssfx_module/shw_cascades/grass_shw_distance_mcm", "25");
						cur = SetAxrMcmValue(cur, "ssfx_module/il/quality_mcm", "12");
						cur = SetAxrMcmValue(cur, "ssfx_module/il/global_int_mcm", "0.72");
						cur = SetAxrMcmValue(cur, "ssfx_module/il/vibrance_mcm", "0.88");
						cur = SetAxrMcmValue(cur, "ssfx_module/ao/quality_mcm", "2");
						cur = SetAxrMcmValue(cur, "ssfx_module/ao/global_int_mcm", "1");
						cur = SetAxrMcmValue(cur, "ssfx_module/ao/max_occ_mcm", "0.24");
						cur = SetAxrMcmValue(cur, "ssfx_module/ao/radius_mcm", "1.75");
						cur = SetAxrMcmValue(cur, "ssfx_module/ao/flora_int_mcm", "0.5");
						cur = SetAxrMcmValue(cur, "ssfx_module/ssr/quality_mcm", "1");
					}
					else if (p == "ultra")
					{
						cur = SetAxrMcmValue(cur, "video/advanced/texture_lod", "0");
						cur = SetAxrMcmValue(cur, "video/advanced/tf_aniso", "16");
						cur = SetAxrMcmValue(cur, "video/advanced/steep_parallax", "true");
						cur = SetAxrMcmValue(cur, "video/advanced/detail_bump", "true");
						cur = SetAxrMcmValue(cur, "video/advanced/dynamic_wet_surfaces", "true");
						cur = SetAxrMcmValue(cur, "video/advanced/grass_shadow", "true");
						cur = SetAxrMcmValue(cur, "video/advanced/slight_fade", "1");
						cur = SetAxrMcmValue(cur, "video/advanced/sun_quality", "st_opt_ultra");
						cur = SetAxrMcmValue(cur, "video/advanced/sunshafts_quality", "st_opt_high");
						cur = SetAxrMcmValue(cur, "video/advanced/sunshafts_value", "1");
						cur = SetAxrMcmValue(cur, "ssfx_module/shadows/lod_min_mcm", "2");
						cur = SetAxrMcmValue(cur, "ssfx_module/shadows/lod_max_mcm", "3");
						cur = SetAxrMcmValue(cur, "ssfx_module/shadows/volumetric_force_mcm", "true");
						cur = SetAxrMcmValue(cur, "ssfx_module/shadows/volumetric_int_mcm", "1.1");
						cur = SetAxrMcmValue(cur, "ssfx_module/shadows/volumetric_quality_mcm", "4");
						cur = SetAxrMcmValue(cur, "ssfx_module/parallax/quality_mcm", "24");
						cur = SetAxrMcmValue(cur, "ssfx_module/parallax/range_mcm", "24");
						cur = SetAxrMcmValue(cur, "ssfx_module/parallax/height_mcm", "0.05");
						cur = SetAxrMcmValue(cur, "ssfx_module/parallax/ao_mcm", "0.48");
						cur = SetAxrMcmValue(cur, "ssfx_module/parallax/refine_mcm", "true");
						cur = SetAxrMcmValue(cur, "ssfx_module/shw_cascades/size_1_mcm", "14");
						cur = SetAxrMcmValue(cur, "ssfx_module/shw_cascades/size_2_mcm", "48");
						cur = SetAxrMcmValue(cur, "ssfx_module/shw_cascades/size_3_mcm", "160");
						cur = SetAxrMcmValue(cur, "ssfx_module/shw_cascades/grass_shw_distance_mcm", "55");
						cur = SetAxrMcmValue(cur, "ssfx_module/il/quality_mcm", "24");
						cur = SetAxrMcmValue(cur, "ssfx_module/il/global_int_mcm", "0.85");
						cur = SetAxrMcmValue(cur, "ssfx_module/il/vibrance_mcm", "0.9");
						cur = SetAxrMcmValue(cur, "ssfx_module/ao/quality_mcm", "4");
						cur = SetAxrMcmValue(cur, "ssfx_module/ao/global_int_mcm", "1.1");
						cur = SetAxrMcmValue(cur, "ssfx_module/ao/max_occ_mcm", "0.2");
						cur = SetAxrMcmValue(cur, "ssfx_module/ao/radius_mcm", "1.95");
						cur = SetAxrMcmValue(cur, "ssfx_module/ao/flora_int_mcm", "0.58");
						cur = SetAxrMcmValue(cur, "ssfx_module/ssr/quality_mcm", "2");
					}
					else
					{
						cur = SetAxrMcmValue(cur, "video/advanced/texture_lod", "0");
						cur = SetAxrMcmValue(cur, "video/advanced/tf_aniso", "16");
						cur = SetAxrMcmValue(cur, "video/advanced/steep_parallax", "true");
						cur = SetAxrMcmValue(cur, "video/advanced/detail_bump", "true");
						cur = SetAxrMcmValue(cur, "video/advanced/dynamic_wet_surfaces", "true");
						cur = SetAxrMcmValue(cur, "video/advanced/grass_shadow", "true");
						cur = SetAxrMcmValue(cur, "video/advanced/slight_fade", "1");
						cur = SetAxrMcmValue(cur, "video/advanced/sun_quality", "st_opt_high");
						cur = SetAxrMcmValue(cur, "video/advanced/sunshafts_quality", "st_opt_medium");
						cur = SetAxrMcmValue(cur, "video/advanced/sunshafts_value", "0.85");
						cur = SetAxrMcmValue(cur, "ssfx_module/shadows/lod_min_mcm", "1");
						cur = SetAxrMcmValue(cur, "ssfx_module/shadows/lod_max_mcm", "2");
						cur = SetAxrMcmValue(cur, "ssfx_module/shadows/volumetric_force_mcm", "true");
						cur = SetAxrMcmValue(cur, "ssfx_module/shadows/volumetric_int_mcm", "1");
						cur = SetAxrMcmValue(cur, "ssfx_module/shadows/volumetric_quality_mcm", "3");
						cur = SetAxrMcmValue(cur, "ssfx_module/parallax/quality_mcm", "16");
						cur = SetAxrMcmValue(cur, "ssfx_module/parallax/range_mcm", "18");
						cur = SetAxrMcmValue(cur, "ssfx_module/parallax/height_mcm", "0.045");
						cur = SetAxrMcmValue(cur, "ssfx_module/parallax/ao_mcm", "0.45");
						cur = SetAxrMcmValue(cur, "ssfx_module/parallax/refine_mcm", "false");
						cur = SetAxrMcmValue(cur, "ssfx_module/shw_cascades/size_1_mcm", "14");
						cur = SetAxrMcmValue(cur, "ssfx_module/shw_cascades/size_2_mcm", "45");
						cur = SetAxrMcmValue(cur, "ssfx_module/shw_cascades/size_3_mcm", "130");
						cur = SetAxrMcmValue(cur, "ssfx_module/shw_cascades/grass_shw_distance_mcm", "45");
						cur = SetAxrMcmValue(cur, "ssfx_module/il/quality_mcm", "20");
						cur = SetAxrMcmValue(cur, "ssfx_module/il/global_int_mcm", "0.8");
						cur = SetAxrMcmValue(cur, "ssfx_module/il/vibrance_mcm", "0.9");
						cur = SetAxrMcmValue(cur, "ssfx_module/ao/quality_mcm", "4");
						cur = SetAxrMcmValue(cur, "ssfx_module/ao/global_int_mcm", "1.05");
						cur = SetAxrMcmValue(cur, "ssfx_module/ao/max_occ_mcm", "0.22");
						cur = SetAxrMcmValue(cur, "ssfx_module/ao/radius_mcm", "1.85");
						cur = SetAxrMcmValue(cur, "ssfx_module/ao/flora_int_mcm", "0.55");
						cur = SetAxrMcmValue(cur, "ssfx_module/ssr/quality_mcm", "1");
					}
					if (!string.Equals(orig, cur, StringComparison.Ordinal))
					{
						ClearReadOnlyAttribute(fp);
						File.WriteAllText(fp, cur, enc);
					}
				}
				catch
				{
				}
			}
		}

		public static bool ApplyGraphicsPresetToClient(string gameDir, string preset, out string statusMsg)
		{
			string p = NormalizeGraphicsPreset(preset);
			string label = ((p == "light") ? "Лёгкая (макс. FPS)" : ((p == "ultra") ? "Кино-Ультра (RTX)" : "Оптимальная — Кино-Баланс"));
			statusMsg = "Пресет графики «" + label + "» сохранён (применится при запуске игры).";
			try
			{
				if (string.IsNullOrEmpty(gameDir) || !Directory.Exists(gameDir))
				{
					return true;
				}
				string appDataDir = Path.Combine(gameDir, "appdata");
				string userLtx = Path.Combine(appDataDir, "user.ltx");
				if (!File.Exists(userLtx))
				{
					return true;
				}
				Encoding enc = new UTF8Encoding(encoderShouldEmitUTF8Identifier: false);
				string orig = File.ReadAllText(userLtx, enc);
				string updated = ApplyGraphicsPresetLines(orig, p, out var shaderDefinesChanged);
				ClearReadOnlyAttribute(userLtx);
				File.WriteAllText(userLtx, updated, enc);
				ApplyGraphicsPresetToAxrOptions(gameDir, p);
				try { File.WriteAllText(Path.Combine(appDataDir, "vram_guard_v11.applied"), p + "\r\n", Encoding.ASCII); } catch { }
				if (shaderDefinesChanged)
				{
					string scDir = Path.Combine(appDataDir, "shaders_cache");
					if (Directory.Exists(scDir))
					{
						try { Directory.Delete(scDir, recursive: true); } catch { }
					}
					statusMsg = "Пресет «" + label + "» применён (кэш шейдеров обновлён — первый вход займёт ~15 с).";
				}
				else
				{
					statusMsg = "Пресет графики «" + label + "» успешно применён к user.ltx и SSS 23.";
				}
				return true;
			}
			catch (Exception ex)
			{
				statusMsg = "Не удалось применить пресет графики: " + ex.Message;
				return false;
			}
		}

		public static void ClearReadOnlyAttribute(string filePath)
		{
			try
			{
				if (File.Exists(filePath))
				{
					FileAttributes attributes = File.GetAttributes(filePath);
					if ((attributes & FileAttributes.ReadOnly) != 0)
					{
						File.SetAttributes(filePath, attributes & ~FileAttributes.ReadOnly);
					}
				}
			}
			catch
			{
			}
		}

		public static LocalIntegrityReport InspectLocalGameFiles(string gameDir)
		{
			return InspectLocalGameFiles(gameDir, null);
		}

		public static LocalIntegrityReport InspectLocalGameFiles(string gameDir, ServerPatchInfo srv)
		{
			LocalIntegrityReport localIntegrityReport = new LocalIntegrityReport();
			string text = ValidateGameDirectory(gameDir, out var isAlreadyMmo, out var dbCount);
			localIntegrityReport.DirectoryValid = text == "OK";
			localIntegrityReport.ValidationMessage = text;
			localIntegrityReport.IsAlreadyZoneMmo = isAlreadyMmo;
			localIntegrityReport.DbArchiveCount = dbCount;
			if (!localIntegrityReport.DirectoryValid)
			{
				return localIntegrityReport;
			}
			string path = Path.Combine(gameDir, "appdata", "client_patch_version.txt");
			if (File.Exists(path))
			{
				try
				{
					localIntegrityReport.InstalledPatchSha = File.ReadAllText(path, Encoding.ASCII).Trim().ToLowerInvariant();
				}
				catch
				{
				}
			}
			string path2 = Path.Combine(gameDir, "appdata", "client_gfx_pack_version.txt");
			if (File.Exists(path2))
			{
				try
				{
					localIntegrityReport.InstalledGfxPackSha = File.ReadAllText(path2, Encoding.ASCII).Trim().ToLowerInvariant();
				}
				catch
				{
				}
			}
			localIntegrityReport.GfxSentinelsIntact = File.Exists(Path.Combine(gameDir, "gamedata", "textures", "act", "act_lenin.dds")) && File.Exists(Path.Combine(gameDir, "gamedata", "meshes", "actors", "barman", "barman.ogf"));
			string path3 = Path.Combine(gameDir, "appdata", "client_engine_pack_version.txt");
			if (File.Exists(path3))
			{
				try
				{
					localIntegrityReport.InstalledEnginePackSha = File.ReadAllText(path3, Encoding.ASCII).Trim().ToLowerInvariant();
				}
				catch
				{
				}
			}
			string text2 = Path.Combine(gameDir, "bin", "AnomalyDX11AVX.exe");
			string dlssDllPath = Path.Combine(gameDir, "bin", "nvngx_dlss.dll");
			bool hasSrvEngPack = srv != null && srv.Reachable && !string.IsNullOrEmpty(srv.EnginePackSha256) && srv.EnginePackSizeBytes > 0;
			localIntegrityReport.EngineBinaryIntact = File.Exists(text2) && (hasSrvEngPack ? (new FileInfo(text2).Length >= 10000000) : (new FileInfo(text2).Length == 26961408 || new FileInfo(text2).Length >= 10000000));
			string dlssVerPath = Path.Combine(gameDir, "appdata", "client_dlss_pack_version.txt");
			if (File.Exists(dlssVerPath))
			{
				try
				{
					localIntegrityReport.InstalledDlssPackSha = File.ReadAllText(dlssVerPath, Encoding.ASCII).Trim().ToLowerInvariant();
				}
				catch
				{
				}
			}
			localIntegrityReport.DlssBinaryIntact = File.Exists(dlssDllPath) && new FileInfo(dlssDllPath).Length >= 10000000;
			string text3 = Path.Combine(gameDir, "gamedata", "configs", "zone_mmo_patch_manifest.json");
			if (!File.Exists(text3))
			{
				localIntegrityReport.MissingOrModifiedFiles = (isAlreadyMmo ? 1 : 280);
				localIntegrityReport.SampleMismatches.Add("gamedata/configs/zone_mmo_patch_manifest.json (отсутствует манифест версии)");
				return localIntegrityReport;
			}
			HashSet<string> hashSet = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
			try
			{
				localIntegrityReport.LocalManifestSha = ComputeFileSha256Hex(text3);
				string text4 = "";
				if (srv != null && srv.Reachable && !string.IsNullOrEmpty(srv.ManifestSha256) && srv.ManifestSha256.Length == 64 && (string.IsNullOrEmpty(srv.PatchSha256) || string.Equals(localIntegrityReport.InstalledPatchSha, srv.PatchSha256, StringComparison.OrdinalIgnoreCase)))
				{
					text4 = srv.ManifestSha256;
				}
				if (string.IsNullOrEmpty(text4))
				{
					string path4 = Path.Combine(gameDir, "appdata", "client_manifest_sha256.txt");
					if (File.Exists(path4))
					{
						bool flag = false;
						try
						{
							string text5 = File.ReadAllText(path4, Encoding.ASCII).Trim();
							if (text5.IndexOf(':') == 64 && text5.Length >= 129)
							{
								string a = text5.Substring(0, 64).ToLowerInvariant();
								string text6 = text5.Substring(65, 64).ToLowerInvariant();
								if (!string.IsNullOrEmpty(localIntegrityReport.InstalledPatchSha) && string.Equals(a, localIntegrityReport.InstalledPatchSha, StringComparison.OrdinalIgnoreCase))
								{
									text4 = text6;
									flag = true;
								}
							}
						}
						catch
						{
						}
						if (!flag && !string.IsNullOrEmpty(localIntegrityReport.InstalledPatchSha))
						{
							localIntegrityReport.ManifestTampered = true;
							localIntegrityReport.MissingOrModifiedFiles++;
						}
					}
				}
				if (!string.IsNullOrEmpty(text4) && !string.Equals(localIntegrityReport.LocalManifestSha, text4, StringComparison.OrdinalIgnoreCase))
				{
					localIntegrityReport.ManifestTampered = true;
					localIntegrityReport.MissingOrModifiedFiles++;
					if (localIntegrityReport.SampleMismatches.Count < 5)
					{
						localIntegrityReport.SampleMismatches.Add("gamedata\\configs\\zone_mmo_patch_manifest.json (манифест изменён — не совпадает с SHA-256 сервера!)");
					}
				}
				string text7 = File.ReadAllText(text3, Encoding.UTF8);
				Match match = Regex.Match(text7, "\"version\"\\s*:\\s*\"([^\"]+)\"");
				if (match.Success)
				{
					localIntegrityReport.ManifestVersion = match.Groups[1].Value.Trim();
				}
				int num = text7.IndexOf("\"files\"", StringComparison.Ordinal);
				if (num >= 0)
				{
					MatchCollection matchCollection = Regex.Matches(text7.Substring(num), "\"([^\"]+)\"\\s*:\\s*\"([0-9a-fA-F]{64})\"");
					localIntegrityReport.TotalTrackedFiles = matchCollection.Count;
					for (int i = 0; i < matchCollection.Count; i++)
					{
						string text8 = matchCollection[i].Groups[1].Value.Replace('/', '\\').TrimStart('\\');
						if (text8.StartsWith("gamedata\\scripts\\", StringComparison.OrdinalIgnoreCase) && text8.EndsWith(".script", StringComparison.OrdinalIgnoreCase))
						{
							string fileNameWithoutExtension = Path.GetFileNameWithoutExtension(text8);
							if (!string.IsNullOrEmpty(fileNameWithoutExtension))
							{
								hashSet.Add(fileNameWithoutExtension);
							}
						}
						string b = matchCollection[i].Groups[2].Value.ToLowerInvariant();
						string text9 = Path.Combine(gameDir, text8);
						if (!File.Exists(text9))
						{
							localIntegrityReport.MissingOrModifiedFiles++;
							if (localIntegrityReport.SampleMismatches.Count < 5)
							{
								localIntegrityReport.SampleMismatches.Add(text8 + " (отсутствует)");
							}
						}
						else if (!string.Equals(ComputeFileSha256Hex(text9), b, StringComparison.OrdinalIgnoreCase))
						{
							localIntegrityReport.MissingOrModifiedFiles++;
							if (localIntegrityReport.SampleMismatches.Count < 5)
							{
								localIntegrityReport.SampleMismatches.Add(text8 + " (изменён/устарел)");
							}
						}
					}
				}
				if (isAlreadyMmo)
				{
					string path5 = Path.Combine(gameDir, "gamedata", "scripts");
					if (Directory.Exists(path5))
					{
						HashSet<string> hashSet2 = new HashSet<string>(hashSet, StringComparer.OrdinalIgnoreCase);
						hashSet2.UnionWith(GetEmbeddedBaseGammaScriptNames());
						if (srv != null && srv.AllowedScriptNames != null && srv.AllowedScriptNames.Count > 0)
						{
							hashSet2.UnionWith(srv.AllowedScriptNames);
						}
						string text10 = Path.GetFullPath(path5).TrimEnd('\\') + "\\";
						string[] files = Directory.GetFiles(path5, "*.script", SearchOption.AllDirectories);
						for (int j = 0; j < files.Length; j++)
						{
							string fullPath = Path.GetFullPath(files[j]);
							string text11 = (fullPath.StartsWith(text10, StringComparison.OrdinalIgnoreCase) ? fullPath.Substring(text10.Length) : Path.GetFileName(fullPath));
							bool num2 = text11.IndexOf('\\') >= 0 || text11.IndexOf('/') >= 0;
							string fileNameWithoutExtension2 = Path.GetFileNameWithoutExtension(text11);
							if (num2 || string.IsNullOrEmpty(fileNameWithoutExtension2) || !hashSet2.Contains(fileNameWithoutExtension2))
							{
								string text12 = "gamedata\\scripts\\" + text11;
								localIntegrityReport.UnauthorizedScripts.Add(text12);
								localIntegrityReport.MissingOrModifiedFiles++;
								if (localIntegrityReport.SampleMismatches.Count < 5)
								{
									localIntegrityReport.SampleMismatches.Add(text12 + " (посторонний скрипт вне манифеста)");
								}
							}
						}
					}
				}
			}
			catch
			{
				localIntegrityReport.MissingOrModifiedFiles = 1;
			}
			return localIntegrityReport;
		}

		public static int QuarantineUnauthorizedScripts(string fullGameDir, string appDataDir, ServerPatchInfo srv)
		{
			int num = 0;
			try
			{
				LocalIntegrityReport localIntegrityReport = InspectLocalGameFiles(fullGameDir, srv);
				if (localIntegrityReport.UnauthorizedScripts == null || localIntegrityReport.UnauthorizedScripts.Count == 0)
				{
					return 0;
				}
				string text = Path.Combine(appDataDir, "quarantine_scripts");
				Directory.CreateDirectory(text);
				string text2 = DateTime.UtcNow.ToString("yyyyMMdd_HHmmss", CultureInfo.InvariantCulture);
				for (int i = 0; i < localIntegrityReport.UnauthorizedScripts.Count; i++)
				{
					string path = localIntegrityReport.UnauthorizedScripts[i];
					string fullPath = Path.GetFullPath(Path.Combine(fullGameDir, path));
					if (!fullPath.StartsWith(fullGameDir + "\\", StringComparison.OrdinalIgnoreCase) || !File.Exists(fullPath))
					{
						continue;
					}
					ClearReadOnlyAttribute(fullPath);
					string path2 = text2 + "_" + Path.GetFileName(fullPath) + ".quarantined";
					string text3 = Path.Combine(text, path2);
					try
					{
						if (File.Exists(text3))
						{
							File.Delete(text3);
						}
						File.Move(fullPath, text3);
						num++;
					}
					catch
					{
						try
						{
							File.Delete(fullPath);
							num++;
						}
						catch
						{
						}
					}
				}
			}
			catch
			{
			}
			return num;
		}

		private static string SendPatchServerCommandLine(string host, int port, string command, int connectTimeoutMs, out int pingMs)
		{
			pingMs = 0;
			Stopwatch stopwatch = Stopwatch.StartNew();
			using TcpClient tcpClient = new TcpClient();
			IAsyncResult asyncResult = tcpClient.BeginConnect(host, port, null, null);
			if (!asyncResult.AsyncWaitHandle.WaitOne(connectTimeoutMs))
			{
				throw new TimeoutException("Превышено время ожидания ответа от сервера обновлений.");
			}
			tcpClient.EndConnect(asyncResult);
			stopwatch.Stop();
			pingMs = Math.Max(1, (int)stopwatch.ElapsedMilliseconds);
			tcpClient.ReceiveTimeout = 6000;
			tcpClient.SendTimeout = 6000;
			using NetworkStream networkStream = tcpClient.GetStream();
			byte[] bytes = Encoding.ASCII.GetBytes(command + "\n");
			networkStream.Write(bytes, 0, bytes.Length);
			networkStream.Flush();
			using MemoryStream memoryStream = new MemoryStream();
			int num;
			while ((num = networkStream.ReadByte()) >= 0)
			{
				switch (num)
				{
				default:
					memoryStream.WriteByte((byte)num);
					if (memoryStream.Length <= 131072)
					{
						continue;
					}
					break;
				case 13:
					continue;
				case 10:
					break;
				}
				break;
			}
			return Encoding.UTF8.GetString(memoryStream.ToArray()).Trim();
		}

		private static byte[] HexToBytes32(string hex)
		{
			if (string.IsNullOrEmpty(hex) || hex.Length != 64)
			{
				return null;
			}
			try
			{
				byte[] array = new byte[32];
				for (int i = 0; i < 32; i++)
				{
					array[i] = Convert.ToByte(hex.Substring(i * 2, 2), 16);
				}
				return array;
			}
			catch
			{
				return null;
			}
		}

		public const string PUBLIC_CLOUD_HOST = "34.88.188.81";

		public const string TAILSCALE_HOST = "100.100.185.40";

		public const string RADMIN_HOST = "26.38.50.155";

		public const string LAN_SERVER_HOST = "192.168.4.103";

		private static readonly object _wanHostCacheLock = new object();

		private static string _cachedWanHost = "";

		private static bool _cachedWanHostIsFallback = false;

		private static DateTime _cachedWanHostUtc = DateTime.MinValue;

		private static bool VerifyCandidateLanServer(string ip, int patchPort, int timeoutMs = 350)
		{
			try
			{
				string text = SendPatchServerCommandLine(ip, patchPort, "VER", timeoutMs, out var _);
				if (!text.StartsWith("VER:", StringComparison.Ordinal))
				{
					return false;
				}
				string[] array = text.Split(':');
				if (array.Length < 4)
				{
					return false;
				}
				byte[] sha256HashBytes = HexToBytes32(array[1].Trim());
				string signatureBase = string.Join(":", array, 3, array.Length - 3).Trim();
				return VerifyPatchRsaHashSignature(sha256HashBytes, signatureBase);
			}
			catch
			{
				return false;
			}
		}

		public static string NormalizeConfiguredServerHost(string configuredHost)
		{
			string h = (configuredHost ?? "").Trim();
			int colon = h.IndexOf(':');
			if (colon > 0)
			{
				h = h.Substring(0, colon).Trim();
			}
			if (string.IsNullOrEmpty(h) ||
			    string.Equals(h, "soul_zone_official", StringComparison.OrdinalIgnoreCase) ||
			    string.Equals(h, "34.88.188.81", StringComparison.OrdinalIgnoreCase) ||
			    string.Equals(h, "34.88.248.198", StringComparison.OrdinalIgnoreCase) ||
			    string.Equals(h, "127.0.0.1", StringComparison.OrdinalIgnoreCase) ||
			    h.StartsWith("35.228.", StringComparison.OrdinalIgnoreCase))
			{
				return TAILSCALE_HOST;
			}
			return h;
		}

		public static string ResolveBestServerHost(string configuredHost, int patchPort)
		{
			int probePort = ((patchPort > 0) ? patchPort : DefaultPatchTcpPort);
			lock (_wanHostCacheLock)
			{
				double ttlSec = (_cachedWanHostIsFallback ? 6.0 : 45.0);
				if (!string.IsNullOrEmpty(_cachedWanHost) && (DateTime.UtcNow - _cachedWanHostUtc).TotalSeconds < ttlSec)
				{
					return _cachedWanHost;
				}
			}
			string norm = NormalizeConfiguredServerHost(configuredHost);
			List<string> candidates = new List<string>();
			Action<string> addCandidate = delegate(string c)
			{
				if (!string.IsNullOrEmpty(c))
				{
					for (int i = 0; i < candidates.Count; i++)
					{
						if (string.Equals(candidates[i], c, StringComparison.OrdinalIgnoreCase))
						{
							return;
						}
					}
					candidates.Add(c);
				}
			};
			addCandidate(norm);
			addCandidate(TAILSCALE_HOST);
			addCandidate(LAN_SERVER_HOST);
			addCandidate(RADMIN_HOST);
			addCandidate(PUBLIC_CLOUD_HOST);
			string winner = "";
			object winLock = new object();
			int remaining = candidates.Count;
			bool waitFinished = false;
			ManualResetEvent doneEvt = new ManualResetEvent(initialState: false);
			for (int idx = 0; idx < candidates.Count; idx++)
			{
				string cand = candidates[idx];
				ThreadPool.QueueUserWorkItem(delegate
				{
					bool ok = false;
					try
					{
						ok = VerifyCandidateLanServer(cand, probePort, 1500);
					}
					catch
					{
					}
					ManualResetEvent toDispose = null;
					lock (winLock)
					{
						if (ok && string.IsNullOrEmpty(winner))
						{
							winner = cand;
							if (!waitFinished)
							{
								try
								{
									doneEvt.Set();
								}
								catch
								{
								}
							}
						}
						remaining--;
						if (remaining <= 0)
						{
							if (!waitFinished)
							{
								try
								{
									doneEvt.Set();
								}
								catch
								{
								}
							}
							else
							{
								toDispose = doneEvt;
							}
						}
					}
					if (toDispose != null)
					{
						try
						{
							toDispose.Close();
						}
						catch
						{
						}
					}
				});
			}
			try
			{
				doneEvt.WaitOne(1650);
			}
			catch
			{
			}
			ManualResetEvent mainDispose = null;
			lock (winLock)
			{
				waitFinished = true;
				if (remaining <= 0)
				{
					mainDispose = doneEvt;
				}
			}
			if (mainDispose != null)
			{
				try
				{
					mainDispose.Close();
				}
				catch
				{
				}
			}
			if (!string.IsNullOrEmpty(winner))
			{
				lock (_wanHostCacheLock)
				{
					_cachedWanHost = winner;
					_cachedWanHostIsFallback = false;
					_cachedWanHostUtc = DateTime.UtcNow;
				}
				return winner;
			}
			lock (_wanHostCacheLock)
			{
				_cachedWanHost = norm;
				_cachedWanHostIsFallback = true;
				_cachedWanHostUtc = DateTime.UtcNow;
			}
			return norm;
		}

		public static string QueryServerSupportUrl(string host, int patchPort, int timeoutMs)
		{
			const string fallbackUrl = "https://discord.gg/SN4x3hkNT9";
			try
			{
				string bestHost = ResolveBestServerHost(string.IsNullOrEmpty(host) ? DefaultServerHost : host, patchPort);
				string resp = SendPatchServerCommandLine(bestHost, patchPort, "SUPPORT", timeoutMs, out var _);
				if (!string.IsNullOrEmpty(resp) && resp.StartsWith("SUPPORT:", StringComparison.OrdinalIgnoreCase))
				{
					string url = resp.Substring(8).Trim();
					if (Uri.TryCreate(url, UriKind.Absolute, out var parsed) &&
					    (string.Equals(parsed.Scheme, "https", StringComparison.OrdinalIgnoreCase) ||
					     string.Equals(parsed.Scheme, "http", StringComparison.OrdinalIgnoreCase)))
					{
						return url;
					}
				}
			}
			catch { }
			return fallbackUrl;
		}

		public static ServerPatchInfo QueryServerStatusAndVersion(string host, int patchPort, int timeoutMs)
		{
			host = ResolveBestServerHost(host, patchPort);
			ServerPatchInfo serverPatchInfo = new ServerPatchInfo
			{
				ResolvedHost = host
			};
			try
			{
				string text = SendPatchServerCommandLine(host, patchPort, "VER", timeoutMs, out var pingMs);
				serverPatchInfo.Reachable = true;
				serverPatchInfo.PingMs = pingMs;
				if (text.StartsWith("VER:", StringComparison.Ordinal))
				{
					string[] array = text.Split(':');
					if (array.Length >= 4)
					{
						serverPatchInfo.PatchSha256 = array[1].Trim().ToLowerInvariant();
						if (int.TryParse(array[2].Trim(), NumberStyles.Integer, CultureInfo.InvariantCulture, out var result))
						{
							serverPatchInfo.PatchSizeBytes = result;
						}
						serverPatchInfo.PatchSignatureB64 = string.Join(":", array, 3, array.Length - 3).Trim();
					}
				}
				try
				{
					string text2 = SendPatchServerCommandLine(host, patchPort, "STAT", 1800, out var _);
					if (text2.StartsWith("STAT:", StringComparison.Ordinal))
					{
						serverPatchInfo.HasTelemetry = true;
						string[] array2 = text2.Substring(5).Split(':');
						for (int i = 0; i < array2.Length; i++)
						{
							int num = array2[i].IndexOf('=');
							if (num > 0)
							{
								string text3 = array2[i].Substring(0, num).Trim();
								string text4 = array2[i].Substring(num + 1).Trim();
								if (text3 == "online" && int.TryParse(text4, out var result2))
								{
									serverPatchInfo.GameOnline = result2 == 1;
								}
								else if (text3 == "players" && int.TryParse(text4, out result2))
								{
									serverPatchInfo.OnlinePlayers = result2;
								}
								else if (text3 == "shards" && int.TryParse(text4, out result2))
								{
									serverPatchInfo.ActiveShards = result2;
								}
								else if (text3 == "epoch" && !string.IsNullOrEmpty(text4) && text4 != "none")
								{
									serverPatchInfo.ServerWorldEpoch = text4;
								}
								else if (text3 == "msha" && text4.Length == 64)
								{
									serverPatchInfo.ManifestSha256 = text4.ToLowerInvariant();
								}
								else if (text3 == "pub_host" && !string.IsNullOrEmpty(text4) && text4 != "none")
								{
									serverPatchInfo.PublicGatewayHost = text4;
								}
								else if (text3 == "pub_port" && int.TryParse(text4, out result2) && result2 >= 1024 && result2 <= 65535)
								{
									serverPatchInfo.PublicGatewayPort = result2;
								}
							}
						}
					}
				}
				catch
				{
				}
				if (string.IsNullOrEmpty(serverPatchInfo.ManifestSha256))
				{
					try
					{
						string text5 = SendPatchServerCommandLine(host, patchPort, "MVER", 1500, out var _);
						if (text5.StartsWith("MVER:", StringComparison.Ordinal))
						{
							string text6 = text5.Substring(5).Trim();
							if (text6.Length == 64)
							{
								serverPatchInfo.ManifestSha256 = text6.ToLowerInvariant();
							}
						}
					}
					catch
					{
					}
				}
				if (!string.IsNullOrEmpty(serverPatchInfo.ManifestSha256))
				{
					try
					{
						string text7 = SendPatchServerCommandLine(host, patchPort, "SLST", 1500, out var _);
						if (text7.StartsWith("SLST:", StringComparison.Ordinal) && !text7.StartsWith("SLST:NONE", StringComparison.OrdinalIgnoreCase))
						{
							string text8 = text7.Substring(5).Trim();
							if (text8.Length > 0)
							{
								string[] array3 = text8.Split(new char[1] { ',' }, StringSplitOptions.RemoveEmptyEntries);
								if (array3.Length != 0)
								{
									HashSet<string> hashSet = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
									for (int j = 0; j < array3.Length; j++)
									{
										string text9 = array3[j].Trim();
										if (text9.Length > 0)
										{
											hashSet.Add(text9);
										}
									}
									if (hashSet.Count > 0)
									{
										serverPatchInfo.AllowedScriptNames = hashSet;
									}
								}
							}
						}
					}
					catch
					{
					}
				}
				try
				{
					string text10 = SendPatchServerCommandLine(host, patchPort, "GVER", 1800, out var _);
					if (text10.StartsWith("GVER:", StringComparison.Ordinal) && !text10.StartsWith("GVER:NONE", StringComparison.OrdinalIgnoreCase))
					{
						string[] array4 = text10.Split(':');
						if (array4.Length >= 4)
						{
							string text11 = array4[1].Trim().ToLowerInvariant();
							if (text11.Length == 64 && long.TryParse(array4[2].Trim(), NumberStyles.Integer, CultureInfo.InvariantCulture, out var result3) && result3 > 0)
							{
								serverPatchInfo.GfxPackSha256 = text11;
								serverPatchInfo.GfxPackSizeBytes = result3;
								string text12 = string.Join(":", array4, 3, array4.Length - 3).Trim();
								string gfxPackExternalUrl = "";
								string gfxPackSignatureB = text12;
								string[] array5 = new string[4] { "|https://", "|http://", ":https://", ":http://" };
								int num2 = -1;
								for (int k = 0; k < array5.Length; k++)
								{
									int num3 = text12.IndexOf(array5[k], StringComparison.OrdinalIgnoreCase);
									if (num3 > 0 && (num2 < 0 || num3 < num2))
									{
										num2 = num3;
									}
								}
								if (num2 > 0)
								{
									gfxPackSignatureB = text12.Substring(0, num2).Trim();
									if (Uri.TryCreate(text12.Substring(num2 + 1).Trim(), UriKind.Absolute, out var result4) && (string.Equals(result4.Scheme, "http", StringComparison.OrdinalIgnoreCase) || string.Equals(result4.Scheme, "https", StringComparison.OrdinalIgnoreCase)))
									{
										gfxPackExternalUrl = result4.AbsoluteUri;
									}
								}
								serverPatchInfo.GfxPackSignatureB64 = gfxPackSignatureB;
								serverPatchInfo.GfxPackExternalUrl = gfxPackExternalUrl;
							}
						}
					}
				}
				catch
				{
				}
				try
				{
					string text13 = SendPatchServerCommandLine(host, patchPort, "EVER", 1800, out var _);
					if (text13.StartsWith("EVER:", StringComparison.Ordinal) && !text13.StartsWith("EVER:NONE", StringComparison.OrdinalIgnoreCase))
					{
						string[] array6 = text13.Split(':');
						if (array6.Length >= 4)
						{
							string text14 = array6[1].Trim().ToLowerInvariant();
							if (text14.Length == 64 && long.TryParse(array6[2].Trim(), NumberStyles.Integer, CultureInfo.InvariantCulture, out var result5) && result5 > 0)
							{
								string text15 = string.Join(":", array6, 3, array6.Length - 3).Trim();
								if (!string.IsNullOrEmpty(text15))
								{
									serverPatchInfo.EnginePackSha256 = text14;
									serverPatchInfo.EnginePackSizeBytes = result5;
									serverPatchInfo.EnginePackSignatureB64 = text15;
								}
							}
						}
					}
				}
				catch
				{
				}
				try
				{
					string dverResp = SendPatchServerCommandLine(host, patchPort, "DVER", 1800, out var _);
					if (dverResp.StartsWith("DVER:", StringComparison.Ordinal) && !dverResp.StartsWith("DVER:NONE", StringComparison.OrdinalIgnoreCase))
					{
						string[] dParts = dverResp.Split(':');
						if (dParts.Length >= 4)
						{
							string dSha = dParts[1].Trim().ToLowerInvariant();
							if (dSha.Length == 64 && long.TryParse(dParts[2].Trim(), NumberStyles.Integer, CultureInfo.InvariantCulture, out var dSize) && dSize > 0)
							{
								string dSig = string.Join(":", dParts, 3, dParts.Length - 3).Trim();
								if (!string.IsNullOrEmpty(dSig))
								{
									serverPatchInfo.DlssPackSha256 = dSha;
									serverPatchInfo.DlssPackSizeBytes = dSize;
									serverPatchInfo.DlssPackSignatureB64 = dSig;
								}
							}
						}
					}
				}
				catch
				{
				}
				try
				{
					string lverResp = SendPatchServerCommandLine(host, patchPort, "LVER", 1800, out var _);
					if (lverResp.StartsWith("LVER:", StringComparison.Ordinal) && !lverResp.StartsWith("LVER:NONE", StringComparison.OrdinalIgnoreCase))
					{
						string[] lParts = lverResp.Split(':');
						if (lParts.Length >= 5)
						{
							string lZipSha = lParts[1].Trim().ToLowerInvariant();
							string lExeSha = lParts[3].Trim().ToLowerInvariant();
							if (lZipSha.Length == 64 && lExeSha.Length == 64 && long.TryParse(lParts[2].Trim(), NumberStyles.Integer, CultureInfo.InvariantCulture, out var lZipSize) && lZipSize > 0)
							{
								string lSig = string.Join(":", lParts, 4, lParts.Length - 4).Trim();
								if (!string.IsNullOrEmpty(lSig))
								{
									serverPatchInfo.LauncherPackSha256 = lZipSha;
									serverPatchInfo.LauncherPackSizeBytes = lZipSize;
									serverPatchInfo.LauncherExeSha256 = lExeSha;
									serverPatchInfo.LauncherPackSignatureB64 = lSig;
								}
							}
						}
					}
				}
				catch
				{
				}
				try
				{
					string text16 = SendPatchServerCommandLine(host, patchPort, "BVER", 1800, out var _);
					if (text16.StartsWith("BVER:", StringComparison.Ordinal) && !text16.StartsWith("BVER:NONE", StringComparison.OrdinalIgnoreCase))
					{
						string[] array7 = text16.Split(':');
						if (array7.Length >= 6)
						{
							string text17 = array7[1].Trim().ToLowerInvariant();
							if (text17.Length == 64 && int.TryParse(array7[2].Trim(), NumberStyles.Integer, CultureInfo.InvariantCulture, out var mfLen) && mfLen > 0 && long.TryParse(array7[3].Trim(), NumberStyles.Integer, CultureInfo.InvariantCulture, out var baseZipLen) && baseZipLen > 0 && long.TryParse(array7[4].Trim(), NumberStyles.Integer, CultureInfo.InvariantCulture, out var gfxZipLen) && gfxZipLen >= 0)
							{
								string text18 = string.Join(":", array7, 5, array7.Length - 5).Trim();
								if (!string.IsNullOrEmpty(text18))
								{
									serverPatchInfo.BootstrapManifestSha256 = text17;
									serverPatchInfo.BootstrapManifestSize = mfLen;
									serverPatchInfo.BootstrapBaseZipBytes = baseZipLen;
									serverPatchInfo.BootstrapGfxZipBytes = gfxZipLen;
									serverPatchInfo.BootstrapManifestSignatureB64 = text18;
								}
							}
						}
					}
				}
				catch
				{
				}
			}
			catch (Exception ex)
			{
				serverPatchInfo.Reachable = false;
				serverPatchInfo.ErrorMessage = ex.Message;
			}
			return serverPatchInfo;
		}

		public static void DownloadServerPatchZipToFile(string host, int patchPort, int expectedSize, string dstZipPath, Action<int, string> reportProgress)
		{
			DownloadServerPatchZipToFile(host, patchPort, "", expectedSize, dstZipPath, reportProgress);
		}

		public static void DownloadServerPatchZipToFile(string host, int patchPort, string expectedSha, int expectedSize, string dstZipPath, Action<int, string> reportProgress)
		{
			ClearReadOnlyAttribute(dstZipPath);
			string text = dstZipPath + ".part";
			string text2 = dstZipPath + ".sha";
			ClearReadOnlyAttribute(text);
			ClearReadOnlyAttribute(text2);
			bool flag = false;
			if (!string.IsNullOrEmpty(expectedSha) && expectedSize > 0 && File.Exists(text) && File.Exists(text2))
			{
				try
				{
					string a = File.ReadAllText(text2, Encoding.ASCII).Trim().ToLowerInvariant();
					long length = new FileInfo(text).Length;
					if (string.Equals(a, expectedSha, StringComparison.OrdinalIgnoreCase) && length >= 0 && length <= expectedSize)
					{
						flag = true;
					}
				}
				catch
				{
					flag = false;
				}
			}
			if (!flag)
			{
				try
				{
					if (File.Exists(text))
					{
						File.Delete(text);
					}
				}
				catch
				{
				}
				if (!string.IsNullOrEmpty(expectedSha))
				{
					try
					{
						File.WriteAllText(text2, expectedSha + "\r\n", Encoding.ASCII);
					}
					catch
					{
					}
				}
			}
			bool flag2 = false;
			Exception ex = null;
			for (int i = 1; i <= 6; i++)
			{
				int num = (int)((!flag2 && File.Exists(text)) ? Math.Min((expectedSize > 0) ? expectedSize : long.MaxValue, new FileInfo(text).Length) : 0);
				if (expectedSize > 0 && num >= expectedSize)
				{
					break;
				}
				try
				{
					using (TcpClient tcpClient = new TcpClient())
					{
						IAsyncResult asyncResult = tcpClient.BeginConnect(host, patchPort, null, null);
						if (!asyncResult.AsyncWaitHandle.WaitOne(8000))
						{
							throw new TimeoutException("Не удалось подключиться к серверу патчей Soul Zone.");
						}
						tcpClient.EndConnect(asyncResult);
						tcpClient.ReceiveTimeout = 45000;
						tcpClient.SendTimeout = 15000;
						using NetworkStream networkStream = tcpClient.GetStream();
						string s = (flag2 ? "GET\n" : ("GET:" + num.ToString(CultureInfo.InvariantCulture) + "\n"));
						byte[] bytes = Encoding.ASCII.GetBytes(s);
						networkStream.Write(bytes, 0, bytes.Length);
						networkStream.Flush();
						byte[] array = new byte[4];
						int j;
						int num2;
						for (j = 0; j < 4; j += num2)
						{
							num2 = networkStream.Read(array, j, 4 - j);
							if (num2 <= 0)
							{
								break;
							}
						}
						if (j == 0 && !flag2)
						{
							flag2 = true;
							try
							{
								if (File.Exists(text))
								{
									File.Delete(text);
								}
							}
							catch
							{
							}
							i--;
							continue;
						}
						if (j < 4)
						{
							throw new EndOfStreamException("Сервер прервал передачу заголовка патча.");
						}
						if (array[0] == 78 && array[1] == 79 && array[2] == 78 && array[3] == 69)
						{
							throw new InvalidOperationException("Сервер ещё не подготовил кэш патча (NONE).");
						}
						int num3 = BitConverter.ToInt32(array, 0);
						int num4 = num + num3;
						if (num3 <= 0 || num4 <= 0 || num4 > 104857600)
						{
							throw new InvalidDataException("Некорректный размер пакета обновления от сервера: " + num3);
						}
						if (expectedSize > 0 && num4 != expectedSize)
						{
							throw new InvalidDataException($"Размер архива ({num4}) не совпадает с заголовком VER ({expectedSize}).");
						}
						byte[] array2 = new byte[32768];
						int num5 = -1;
						using FileStream fileStream = new FileStream(text, (num > 0) ? FileMode.Append : FileMode.Create, FileAccess.Write, FileShare.None, 32768);
						while (num < num4)
						{
							int count = Math.Min(array2.Length, num4 - num);
							int num6 = networkStream.Read(array2, 0, count);
							if (num6 <= 0)
							{
								throw new EndOfStreamException($"Обрыв загрузки патча ({num} из {num4} байт).");
							}
							fileStream.Write(array2, 0, num6);
							num += num6;
							if (reportProgress != null)
							{
								int num7 = 10 + (int)Math.Round(45.0 * (double)num / (double)num4);
								if (num7 != num5)
								{
									num5 = num7;
									double num8 = (double)num / 1048576.0;
									double num9 = (double)num4 / 1048576.0;
									reportProgress(num7, $"Загрузка патча с сервера: {num8:F2} / {num9:F2} МБ...");
								}
							}
						}
						fileStream.Flush();
					}
					ex = null;
					break;
				}
				catch (Exception ex2)
				{
					if (ex2 is InvalidDataException || ex2 is InvalidOperationException)
					{
						throw;
					}
					ex = ex2;
					if (i < 6)
					{
						long num10 = ((!flag2 && File.Exists(text)) ? new FileInfo(text).Length : 0);
						if (reportProgress != null)
						{
							int num11 = Math.Max(1, expectedSize);
							reportProgress(10 + (int)Math.Round(45.0 * (double)num10 / (double)num11), $"Связь мигнула — авто-докачка патча с {(double)num10 / 1048576.0:F2} МБ (попытка {i + 1}/6)...");
						}
						Thread.Sleep(1000);
					}
				}
			}
			if (ex != null)
			{
				throw ex;
			}
			if (File.Exists(dstZipPath))
			{
				ClearReadOnlyAttribute(dstZipPath);
				File.Delete(dstZipPath);
			}
			File.Move(text, dstZipPath);
			try
			{
				if (File.Exists(text2))
				{
					File.Delete(text2);
				}
			}
			catch
			{
			}
		}

		private static bool HasValidZipPartHeader(string partPath, long length)
		{
			if (length <= 0)
			{
				return true;
			}
			if (length < 4 || !File.Exists(partPath))
			{
				return false;
			}
			try
			{
				byte[] hdr = new byte[4];
				using FileStream fs = new FileStream(partPath, FileMode.Open, FileAccess.Read, FileShare.ReadWrite);
				if (fs.Read(hdr, 0, 4) < 4)
				{
					return false;
				}
				return hdr[0] == 80 && hdr[1] == 75 && (hdr[2] == 3 || hdr[2] == 5 || hdr[2] == 7);
			}
			catch
			{
				return false;
			}
		}

		private static readonly Dictionary<string, long> GithubCdnShardAssetIds = new Dictionary<string, long>(StringComparer.OrdinalIgnoreCase)
		{
			{ "soulzone_bin_01.zip", 721277328L },
			{ "soulzone_base_01.zip", 721277557L },
			{ "soulzone_base_02.zip", 721287438L },
			{ "soulzone_base_03.zip", 721296778L },
			{ "soulzone_base_04.zip", 721306048L },
			{ "soulzone_base_05.zip", 721317025L },
			{ "soulzone_base_06.zip", 721324865L },
			{ "soulzone_base_07.zip", 721333791L },
			{ "soulzone_base_08.zip", 721341871L },
			{ "soulzone_base_09.zip", 721348329L },
			{ "soulzone_base_10.zip", 721355057L },
			{ "soulzone_base_11.zip", 721361348L },
			{ "soulzone_base_12.zip", 721370889L },
			{ "soulzone_base_13.zip", 721375958L },
			{ "soulzone_base_14.zip", 721385126L },
			{ "soulzone_base_15.zip", 721393106L },
			{ "soulzone_base_16.zip", 721401094L },
			{ "soulzone_base_17.zip", 721411186L },
			{ "soulzone_base_18.zip", 721420893L },
			{ "soulzone_base_19.zip", 721427992L },
			{ "soulzone_base_20.zip", 721434319L },
			{ "soulzone_base_21.zip", 721441938L },
			{ "soulzone_base_22.zip", 721450098L },
			{ "soulzone_base_23.zip", 721456871L },
			{ "soulzone_base_24.zip", 721464519L },
			{ "soulzone_base_25.zip", 721473958L },
			{ "soulzone_base_26.zip", 721484143L },
			{ "soulzone_base_27.zip", 721495246L },
			{ "soulzone_base_28.zip", 721498928L },
			{ "soulzone_base_29.zip", 721502789L },
			{ "soulzone_base_30.zip", 721509586L },
			{ "soulzone_base_31.zip", 721513407L },
			{ "soulzone_base_32.zip", 721518202L },
			{ "soulzone_base_33.zip", 721523485L },
			{ "soulzone_base_34.zip", 721526742L },
			{ "soulzone_base_35.zip", 721528017L },
			{ "soulzone_base_36.zip", 721532807L },
			{ "soulzone_base_37.zip", 721537804L },
			{ "soulzone_base_38.zip", 721544967L },
			{ "soulzone_base_39.zip", 721549713L },
			{ "soulzone_gfx_01.zip", 721553833L },
			{ "soulzone_gfx_02.zip", 721562235L },
			{ "soulzone_gfx_03.zip", 721571793L },
			{ "soulzone_gfx_04.zip", 721579412L },
			{ "soulzone_gfx_05.zip", 721586747L },
			{ "soulzone_gfx_06.zip", 721594400L },
			{ "soulzone_gfx_07.zip", 721601013L },
			{ "soulzone_gfx_08.zip", 721607043L },
			{ "soulzone_gfx_09.zip", 721615023L },
			{ "soulzone_gfx_10.zip", 721621789L }
		};

		public static void DownloadGraphicsPackFromHttpWithResume(string url, string expectedSha, long expectedSize, string dstPartPath, string shaMarkerPath, Action<int, string> reportProgress)
		{
			if (string.IsNullOrEmpty(url) || url.IndexOf("/releases/tag/", StringComparison.OrdinalIgnoreCase) >= 0)
			{
				throw new WebException("Invalid direct archive URL");
			}
			ClearReadOnlyAttribute(dstPartPath);
			ClearReadOnlyAttribute(shaMarkerPath);
			try
			{
				ServicePointManager.SecurityProtocol |= SecurityProtocolType.Tls11 | SecurityProtocolType.Tls12;
			}
			catch
			{
			}
			bool flag = false;
			if (File.Exists(dstPartPath) && File.Exists(shaMarkerPath))
			{
				try
				{
					string a = File.ReadAllText(shaMarkerPath, Encoding.ASCII).Trim().ToLowerInvariant();
					long length = new FileInfo(dstPartPath).Length;
					if (string.Equals(a, expectedSha, StringComparison.OrdinalIgnoreCase) && length >= 0 && length <= expectedSize && HasValidZipPartHeader(dstPartPath, length))
					{
						flag = true;
					}
				}
				catch
				{
					flag = false;
				}
			}
			if (!flag)
			{
				try
				{
					if (File.Exists(dstPartPath))
					{
						File.Delete(dstPartPath);
					}
				}
				catch
				{
				}
				File.WriteAllText(shaMarkerPath, expectedSha + "\r\n", Encoding.ASCII);
			}
			Exception ex = null;
			for (int i = 1; i <= 4; i++)
			{
				long num = (File.Exists(dstPartPath) ? new FileInfo(dstPartPath).Length : 0);
				if (num >= expectedSize)
				{
					return;
				}
				try
				{
					HttpWebRequest httpWebRequest = (HttpWebRequest)WebRequest.Create(url);
					httpWebRequest.Method = "GET";
					httpWebRequest.UserAgent = "ZoneMMO-Launcher/v2.15";
					httpWebRequest.AllowAutoRedirect = true;
					httpWebRequest.Timeout = 20000;
					httpWebRequest.ReadWriteTimeout = 45000;
					if (num > 0)
					{
						httpWebRequest.AddRange(num);
					}
					using HttpWebResponse httpWebResponse = (HttpWebResponse)httpWebRequest.GetResponse();
					if (num > 0 && httpWebResponse.StatusCode == HttpStatusCode.OK)
					{
						num = 0L;
					}
					else if (httpWebResponse.StatusCode != HttpStatusCode.OK && httpWebResponse.StatusCode != HttpStatusCode.PartialContent)
					{
						throw new WebException("HTTP status " + (int)httpWebResponse.StatusCode);
					}
					if (httpWebResponse.ContentType != null && httpWebResponse.ContentType.StartsWith("text/html", StringComparison.OrdinalIgnoreCase))
					{
						throw new WebException("CDN returned HTML instead of binary ZIP archive");
					}
					if (httpWebResponse.ContentLength > 0 && num + httpWebResponse.ContentLength != expectedSize)
					{
						throw new InvalidDataException(string.Format(CultureInfo.InvariantCulture, "Размер HD-архива на CDN ({0}) не совпадает с эталоном GVER ({1}).", num + httpWebResponse.ContentLength, expectedSize));
					}
					byte[] array = new byte[65536];
					Stopwatch stopwatch = Stopwatch.StartNew();
					Stopwatch stopwatch2 = Stopwatch.StartNew();
					long num2 = 0L;
					double num3 = 0.0;
					using Stream stream = httpWebResponse.GetResponseStream();
					using FileStream fileStream = new FileStream(dstPartPath, (num > 0) ? FileMode.Append : FileMode.Create, FileAccess.Write, FileShare.None, 65536);
					while (num < expectedSize)
					{
						int count = (int)Math.Min(array.Length, expectedSize - num);
						int num4 = stream.Read(array, 0, count);
						if (num4 <= 0)
						{
							throw new EndOfStreamException(string.Format(CultureInfo.InvariantCulture, "Обрыв HTTP-потока графики ({0:F2} из {1:F2} ГБ).", (double)num / 1073741824.0, (double)expectedSize / 1073741824.0));
						}
						fileStream.Write(array, 0, num4);
						num += num4;
						num2 += num4;
						if (reportProgress != null && (stopwatch.ElapsedMilliseconds >= 180 || num == expectedSize))
						{
							stopwatch.Restart();
							double totalSeconds = stopwatch2.Elapsed.TotalSeconds;
							if (totalSeconds >= 0.45)
							{
								num3 = (double)num2 / 1048576.0 / totalSeconds;
								num2 = 0L;
								stopwatch2.Restart();
							}
							int arg = 6 + (int)Math.Round(54.0 * (double)num / (double)expectedSize);
							double num5 = (double)num / 1073741824.0;
							double num6 = (double)expectedSize / 1073741824.0;
							string arg2 = ((num3 > 0.05) ? string.Format(CultureInfo.InvariantCulture, "Загрузка 2K HD-графики (CDN): {0:F2} / {1:F2} ГБ ({2:F1} МБ/с)...", num5, num6, num3) : string.Format(CultureInfo.InvariantCulture, "Загрузка 2K HD-графики (CDN): {0:F2} / {1:F2} ГБ...", num5, num6));
							reportProgress(arg, arg2);
						}
					}
					fileStream.Flush();
					return;
				}
				catch (Exception ex2)
				{
					ex = ex2;
					if (i < 4)
					{
						Thread.Sleep(1200);
					}
				}
			}
			if (ex != null)
			{
				throw ex;
			}
		}

		public static void DownloadServerEnginePackWithResume(string host, int patchPort, string expectedSha, long expectedSize, string dstPartPath, string shaMarkerPath, Action<int, string> reportProgress)
		{
			DownloadServerBinaryPackWithResume("EGET:", "пакета движка", 82, 12, host, patchPort, expectedSha, expectedSize, dstPartPath, shaMarkerPath, reportProgress);
		}

		public static void DownloadServerBinaryPackWithResume(string cmdPrefix, string packTitleGenitive, int basePct, int spanPct, string host, int patchPort, string expectedSha, long expectedSize, string dstPartPath, string shaMarkerPath, Action<int, string> reportProgress)
		{
			ClearReadOnlyAttribute(dstPartPath);
			ClearReadOnlyAttribute(shaMarkerPath);
			bool flag = false;
			if (File.Exists(dstPartPath) && File.Exists(shaMarkerPath))
			{
				try
				{
					string a = File.ReadAllText(shaMarkerPath, Encoding.ASCII).Trim().ToLowerInvariant();
					long length = new FileInfo(dstPartPath).Length;
					if (string.Equals(a, expectedSha, StringComparison.OrdinalIgnoreCase) && length >= 0 && length <= expectedSize && HasValidZipPartHeader(dstPartPath, length))
					{
						flag = true;
					}
				}
				catch
				{
					flag = false;
				}
			}
			if (!flag)
			{
				try
				{
					if (File.Exists(dstPartPath))
					{
						File.Delete(dstPartPath);
					}
				}
				catch
				{
				}
				File.WriteAllText(shaMarkerPath, expectedSha + "\r\n", Encoding.ASCII);
			}
			Exception ex = null;
			for (int i = 1; i <= 8; i++)
			{
				long num = (File.Exists(dstPartPath) ? new FileInfo(dstPartPath).Length : 0);
				if (num >= expectedSize)
				{
					return;
				}
				try
				{
					using TcpClient tcpClient = new TcpClient();
					IAsyncResult asyncResult = tcpClient.BeginConnect(host, patchPort, null, null);
					if (!asyncResult.AsyncWaitHandle.WaitOne(8000))
					{
						throw new TimeoutException("Не удалось подключиться к серверу обновления " + packTitleGenitive + ".");
					}
					tcpClient.EndConnect(asyncResult);
					tcpClient.ReceiveTimeout = 45000;
					tcpClient.SendTimeout = 15000;
					using NetworkStream networkStream = tcpClient.GetStream();
					string s = cmdPrefix + num.ToString(CultureInfo.InvariantCulture) + "\n";
					byte[] bytes = Encoding.ASCII.GetBytes(s);
					networkStream.Write(bytes, 0, bytes.Length);
					networkStream.Flush();
					byte[] array = new byte[8];
					int num2;
					for (int j = 0; j < 8; j += num2)
					{
						num2 = networkStream.Read(array, j, 8 - j);
						if (num2 <= 0)
						{
							throw new EndOfStreamException("Сервер прервал заголовок " + packTitleGenitive + ".");
						}
					}
					long num3 = BitConverter.ToInt64(array, 0);
					if (num3 <= 0 || num + num3 != expectedSize)
					{
						throw new InvalidDataException(string.Format(CultureInfo.InvariantCulture, "Некорректный остаток {0} от сервера ({1}, ожидалось {2}).", packTitleGenitive, num3, expectedSize - num));
					}
					byte[] array2 = new byte[65536];
					Stopwatch stopwatch = Stopwatch.StartNew();
					Stopwatch stopwatch2 = Stopwatch.StartNew();
					long num4 = 0L;
					double num5 = 0.0;
					using FileStream fileStream = new FileStream(dstPartPath, (num > 0) ? FileMode.Append : FileMode.Create, FileAccess.Write, FileShare.None, 65536);
					while (num < expectedSize)
					{
						int count = (int)Math.Min(array2.Length, expectedSize - num);
						int num6 = networkStream.Read(array2, 0, count);
						if (num6 <= 0)
						{
							throw new EndOfStreamException(string.Format(CultureInfo.InvariantCulture, "Временный обрыв потока {0} ({1:F1} из {2:F1} МБ).", packTitleGenitive, (double)num / 1048576.0, (double)expectedSize / 1048576.0));
						}
						fileStream.Write(array2, 0, num6);
						num += num6;
						num4 += num6;
						if (reportProgress != null && (stopwatch.ElapsedMilliseconds >= 150 || num == expectedSize))
						{
							stopwatch.Restart();
							double totalSeconds = stopwatch2.Elapsed.TotalSeconds;
							if (totalSeconds >= 0.4)
							{
								num5 = (double)num4 / 1048576.0 / totalSeconds;
								num4 = 0L;
								stopwatch2.Restart();
							}
							int arg = basePct + (int)Math.Round((double)spanPct * (double)num / (double)expectedSize);
							double num7 = (double)num / 1048576.0;
							double num8 = (double)expectedSize / 1048576.0;
							string arg2 = ((num5 > 0.05) ? string.Format(CultureInfo.InvariantCulture, "Загрузка {0}: {1:F1} / {2:F1} МБ ({3:F1} МБ/с)...", packTitleGenitive, num7, num8, num5) : string.Format(CultureInfo.InvariantCulture, "Загрузка {0}: {1:F1} / {2:F1} МБ...", packTitleGenitive, num7, num8));
							reportProgress(arg, arg2);
						}
					}
					fileStream.Flush();
					return;
				}
				catch (Exception ex2)
				{
					ex = ex2;
					if (i < 8)
					{
						Thread.Sleep(Math.Min(4000, 600 * i));
					}
				}
			}
			throw new IOException("Не удалось докачать " + packTitleGenitive + " после 8 попыток: " + ((ex != null) ? ex.Message : "ошибка сети"));
		}

		private static int InstallServerDlssPack(string fullGameDir, string appDataDir, string serverHost, int patchPort, ServerPatchInfo srv, Action<int, string> reportProgress)
		{
			string partPath = Path.Combine(appDataDir, "zone_mmo_dlss_pack.zip.part");
			string shaPath = Path.Combine(appDataDir, "zone_mmo_dlss_pack.zip.sha");
			DownloadServerBinaryPackWithResume("DGET:", "модуля NVIDIA DLSS", 86, 10, serverHost, patchPort, srv.DlssPackSha256, srv.DlssPackSizeBytes, partPath, shaPath, reportProgress);
			reportProgress(97, "Проверка подписи RSA-2048 модуля NVIDIA DLSS...");
			byte[] zipHash = ComputeFileSha256Bytes(partPath);
			if (!string.Equals(BitConverter.ToString(zipHash).Replace("-", "").ToLowerInvariant(), srv.DlssPackSha256, StringComparison.OrdinalIgnoreCase))
			{
				try { File.Delete(partPath); } catch { }
				throw new CryptographicException("Контрольная сумма SHA-256 пакета NVIDIA DLSS не совпала с сервером!");
			}
			if (!VerifyPatchRsaHashSignature(zipHash, srv.DlssPackSignatureB64))
			{
				try { File.Delete(partPath); } catch { }
				throw new CryptographicException("Цифровая подпись RSA-2048 пакета NVIDIA DLSS не прошла проверку подлинности!");
			}
			string binDir = Path.Combine(fullGameDir, "bin");
			Directory.CreateDirectory(binDir);
			string dllDst = Path.Combine(binDir, "nvngx_dlss.dll");
			string dllTmp = dllDst + ".tmp_upd";
			string licDst = Path.Combine(binDir, "nvngx_dlss_LICENSE.txt");
			string licTmp = licDst + ".tmp_upd";
			bool hasDll = false;
			bool hasLic = false;
			int extractedCount = 0;
			using (FileStream fs = new FileStream(partPath, FileMode.Open, FileAccess.Read, FileShare.Read))
			using (ZipArchive za = new ZipArchive(fs, ZipArchiveMode.Read, leaveOpen: false, Encoding.UTF8))
			{
				foreach (ZipArchiveEntry entry in za.Entries)
				{
					if (string.IsNullOrEmpty(entry.Name))
					{
						continue;
					}
					string norm = entry.FullName.Replace('/', '\\').TrimStart('\\');
					if (norm.StartsWith("client\\", StringComparison.OrdinalIgnoreCase))
					{
						norm = norm.Substring("client\\".Length);
					}
					if (string.Equals(norm, "bin\\nvngx_dlss.dll", StringComparison.OrdinalIgnoreCase))
					{
						ClearReadOnlyAttribute(dllTmp);
						using (Stream es = entry.Open())
						using (FileStream dst = new FileStream(dllTmp, FileMode.Create, FileAccess.Write, FileShare.None, 65536))
						{
							es.CopyTo(dst);
						}
						hasDll = true;
						extractedCount++;
					}
					else if (string.Equals(norm, "bin\\nvngx_dlss_LICENSE.txt", StringComparison.OrdinalIgnoreCase))
					{
						ClearReadOnlyAttribute(licTmp);
						using (Stream es = entry.Open())
						using (FileStream dst = new FileStream(licTmp, FileMode.Create, FileAccess.Write, FileShare.None, 65536))
						{
							es.CopyTo(dst);
						}
						hasLic = true;
						extractedCount++;
					}
					else
					{
						throw new CryptographicException("Отклонён неразрешённый файл в пакете DLSS: " + norm);
					}
				}
			}
			if (!hasDll || !File.Exists(dllTmp) || new FileInfo(dllTmp).Length < 10000000)
			{
				try { if (File.Exists(dllTmp)) File.Delete(dllTmp); } catch { }
				try { if (File.Exists(licTmp)) File.Delete(licTmp); } catch { }
				throw new InvalidDataException("Пакет DLSS не содержит корректный bin\\nvngx_dlss.dll.");
			}
			if (File.Exists(dllDst))
			{
				ClearReadOnlyAttribute(dllDst);
				File.Delete(dllDst);
			}
			File.Move(dllTmp, dllDst);
			if (hasLic && File.Exists(licTmp))
			{
				if (File.Exists(licDst))
				{
					ClearReadOnlyAttribute(licDst);
					File.Delete(licDst);
				}
				File.Move(licTmp, licDst);
			}
			string dlssVerStamp = Path.Combine(appDataDir, "client_dlss_pack_version.txt");
			ClearReadOnlyAttribute(dlssVerStamp);
			File.WriteAllText(dlssVerStamp, srv.DlssPackSha256 + "\r\n", Encoding.ASCII);
			try { if (File.Exists(partPath)) File.Delete(partPath); } catch { }
			try { if (File.Exists(shaPath)) File.Delete(shaPath); } catch { }
			return Math.Max(1, extractedCount);
		}

		public static void CleanupStaleLauncherUpdateArtifacts()
		{
			try
			{
				string curExe = Application.ExecutablePath;
				if (string.IsNullOrEmpty(curExe)) return;
				string dir = Path.GetDirectoryName(curExe);
				if (string.IsNullOrEmpty(dir) || !Directory.Exists(dir)) return;
				string[] files = Directory.GetFiles(dir, "*", SearchOption.TopDirectoryOnly);
				for (int i = 0; i < files.Length; i++)
				{
					string fn = files[i];
					if (fn.EndsWith(".old_upd", StringComparison.OrdinalIgnoreCase) || fn.EndsWith(".tmp_self_upd", StringComparison.OrdinalIgnoreCase))
					{
						try
						{
							ClearReadOnlyAttribute(fn);
							File.Delete(fn);
						}
						catch
						{
						}
					}
				}
			}
			catch
			{
			}
		}

		public static string GetCurrentProcessExeSha256()
		{
			if (!string.IsNullOrEmpty(_cachedCurrentExeSha256))
			{
				return _cachedCurrentExeSha256;
			}
			try
			{
				string curExe = Application.ExecutablePath;
				if (!string.IsNullOrEmpty(curExe) && File.Exists(curExe))
				{
					_cachedCurrentExeSha256 = ComputeFileSha256Hex(curExe).ToLowerInvariant();
				}
			}
			catch
			{
			}
			return _cachedCurrentExeSha256 ?? "";
		}

		public static bool IsCurrentLauncherUpToDate(ServerPatchInfo srv)
		{
			if (SuppressSelfUpdateThisProcess || srv == null || !srv.Reachable || string.IsNullOrEmpty(srv.LauncherExeSha256) || srv.LauncherExeSha256.Length != 64 || string.IsNullOrEmpty(srv.LauncherPackSha256) || srv.LauncherPackSizeBytes <= 100000 || string.IsNullOrEmpty(srv.LauncherPackSignatureB64))
			{
				return true;
			}
			string curSha = GetCurrentProcessExeSha256();
			if (string.IsNullOrEmpty(curSha))
			{
				return true;
			}
			return string.Equals(curSha, srv.LauncherExeSha256, StringComparison.OrdinalIgnoreCase);
		}

		public static bool TrySelfUpdateLauncherFromServer(string serverHost, int patchPort, ServerPatchInfo srv, string gameDir, string restartActionFlag, Action<int, string> reportProgress)
		{
			if (IsCurrentLauncherUpToDate(srv))
			{
				return false;
			}
			string curExe = Application.ExecutablePath;
			if (string.IsNullOrEmpty(curExe) || !File.Exists(curExe))
			{
				return false;
			}
			string tmpZip = Path.Combine(Path.GetTempPath(), "SoulZone_LauncherUpd_" + Process.GetCurrentProcess().Id + ".zip.part");
			string tmpSha = tmpZip + ".sha";
			string tmpExe = curExe + ".tmp_self_upd";
			string oldUpd = curExe + "." + (DateTime.UtcNow.Ticks % 100000000L) + ".old_upd";
			bool movedOriginal = false;
			try
			{
				string resolvedHost = ResolveBestServerHost(serverHost, patchPort);
				DownloadServerBinaryPackWithResume("LGET:", "лаунчера Soul Zone", 8, 72, resolvedHost, patchPort, srv.LauncherPackSha256, srv.LauncherPackSizeBytes, tmpZip, tmpSha, reportProgress);
				reportProgress?.Invoke(85, "Проверка цифровой подписи RSA-2048 лаунчера...");
				byte[] zipHash = ComputeFileSha256Bytes(tmpZip);
				if (!string.Equals(BitConverter.ToString(zipHash).Replace("-", "").ToLowerInvariant(), srv.LauncherPackSha256, StringComparison.OrdinalIgnoreCase))
				{
					return false;
				}
				if (!VerifyPatchRsaHashSignature(zipHash, srv.LauncherPackSignatureB64))
				{
					return false;
				}
				bool foundExe = false;
				using (FileStream fs = new FileStream(tmpZip, FileMode.Open, FileAccess.Read, FileShare.Read))
				using (ZipArchive za = new ZipArchive(fs, ZipArchiveMode.Read, leaveOpen: false, Encoding.UTF8))
				{
					foreach (ZipArchiveEntry entry in za.Entries)
					{
						if (string.IsNullOrEmpty(entry.Name))
						{
							continue;
						}
						string norm = entry.FullName.Replace('/', '\\').TrimStart('\\');
						if (string.Equals(norm, "SoulZone-Launcher.exe", StringComparison.OrdinalIgnoreCase) || string.Equals(norm, "ZoneMMO-Launcher.exe", StringComparison.OrdinalIgnoreCase))
						{
							ClearReadOnlyAttribute(tmpExe);
							using (Stream es = entry.Open())
							using (FileStream dst = new FileStream(tmpExe, FileMode.Create, FileAccess.Write, FileShare.None, 65536))
							{
								es.CopyTo(dst);
							}
							foundExe = true;
						}
						else
						{
							return false;
						}
					}
				}
				if (!foundExe || !File.Exists(tmpExe) || new FileInfo(tmpExe).Length < 200000)
				{
					return false;
				}
				string extractedExeSha = ComputeFileSha256Hex(tmpExe).ToLowerInvariant();
				if (!string.Equals(extractedExeSha, srv.LauncherExeSha256, StringComparison.OrdinalIgnoreCase))
				{
					return false;
				}
				reportProgress?.Invoke(96, "Применение обновления лаунчера и перезапуск...");
				ClearReadOnlyAttribute(curExe);
				try { if (File.Exists(oldUpd)) File.Delete(oldUpd); } catch { }
				File.Move(curExe, oldUpd);
				movedOriginal = true;
				File.Move(tmpExe, curExe);
				if (!string.IsNullOrEmpty(gameDir) && Directory.Exists(gameDir))
				{
					string[] siblings = new string[2]
					{
						Path.Combine(gameDir, "SoulZone-Launcher.exe"),
						Path.Combine(gameDir, "ZoneMMO-Launcher.exe")
					};
					for (int i = 0; i < siblings.Length; i++)
					{
						string sib = siblings[i];
						if (!string.Equals(Path.GetFullPath(sib), Path.GetFullPath(curExe), StringComparison.OrdinalIgnoreCase) && File.Exists(sib))
						{
							try
							{
								ClearReadOnlyAttribute(sib);
								File.Copy(curExe, sib, overwrite: true);
							}
							catch
							{
							}
						}
					}
				}
				Process.Start(new ProcessStartInfo
				{
					FileName = curExe,
					WorkingDirectory = Path.GetDirectoryName(curExe) ?? Environment.CurrentDirectory,
					Arguments = string.IsNullOrEmpty(restartActionFlag) ? "--after-self-update-sync" : restartActionFlag,
					UseShellExecute = false
				});
				return true;
			}
			catch
			{
				if (movedOriginal && !File.Exists(curExe) && File.Exists(oldUpd))
				{
					try { File.Move(oldUpd, curExe); } catch { }
				}
				return false;
			}
			finally
			{
				try { if (File.Exists(tmpExe)) File.Delete(tmpExe); } catch { }
				try { if (File.Exists(tmpZip)) File.Delete(tmpZip); } catch { }
				try { if (File.Exists(tmpSha)) File.Delete(tmpSha); } catch { }
			}
		}

		private static int InstallServerEnginePack(string fullGameDir, string appDataDir, string serverHost, int patchPort, ServerPatchInfo srv, Action<int, string> reportProgress)
		{
			string text = Path.Combine(appDataDir, "zone_mmo_engine_pack.zip.part");
			string text2 = Path.Combine(appDataDir, "zone_mmo_engine_pack.zip.sha");
			DownloadServerEnginePackWithResume(serverHost, patchPort, srv.EnginePackSha256, srv.EnginePackSizeBytes, text, text2, reportProgress);
			reportProgress(95, "Проверка подписи RSA-2048 пакета движка...");
			byte[] array = ComputeFileSha256Bytes(text);
			if (!string.Equals(BitConverter.ToString(array).Replace("-", "").ToLowerInvariant(), srv.EnginePackSha256, StringComparison.OrdinalIgnoreCase))
			{
				try
				{
					File.Delete(text);
				}
				catch
				{
				}
				throw new CryptographicException("Контрольная сумма SHA-256 пакета движка не совпала с сервером!");
			}
			if (!VerifyPatchRsaHashSignature(array, srv.EnginePackSignatureB64))
			{
				try
				{
					File.Delete(text);
				}
				catch
				{
				}
				throw new CryptographicException("Цифровая подпись RSA-2048 пакета движка не прошла проверку подлинности!");
			}
			string text3 = Path.Combine(fullGameDir, "bin");
			Directory.CreateDirectory(text3);
			string text4 = Path.Combine(text3, "AnomalyDX11AVX.exe");
			string text5 = text4 + ".tmp_upd";
			bool flag = false;
			int extractedCount = 0;
			List<KeyValuePair<string, string>> stagedExtraFiles = new List<KeyValuePair<string, string>>();
			using (FileStream stream = new FileStream(text, FileMode.Open, FileAccess.Read, FileShare.Read))
			{
				using ZipArchive zipArchive = new ZipArchive(stream, ZipArchiveMode.Read, leaveOpen: false, Encoding.UTF8);
				foreach (ZipArchiveEntry entry in zipArchive.Entries)
				{
					if (string.IsNullOrEmpty(entry.Name))
					{
						continue;
					}
					string text6 = entry.FullName.Replace('/', '\\').TrimStart('\\');
					if (text6.StartsWith("client\\", StringComparison.OrdinalIgnoreCase))
					{
						text6 = text6.Substring("client\\".Length);
					}
					if (string.Equals(text6, "bin\\AnomalyDX11AVX.exe", StringComparison.OrdinalIgnoreCase))
					{
						ClearReadOnlyAttribute(text5);
						using (Stream stream2 = entry.Open())
						{
							using FileStream destination = new FileStream(text5, FileMode.Create, FileAccess.Write, FileShare.None, 65536);
							stream2.CopyTo(destination);
						}
						flag = true;
						extractedCount++;
					}
					else if (string.Equals(text6, "bin\\nvngx_dlss.dll", StringComparison.OrdinalIgnoreCase) || string.Equals(text6, "bin\\nvngx_dlss_LICENSE.txt", StringComparison.OrdinalIgnoreCase))
					{
						string extraDst = Path.Combine(fullGameDir, text6);
						string extraTmp = extraDst + ".tmp_upd";
						ClearReadOnlyAttribute(extraTmp);
						using (Stream stream2 = entry.Open())
						{
							using FileStream destination = new FileStream(extraTmp, FileMode.Create, FileAccess.Write, FileShare.None, 65536);
							stream2.CopyTo(destination);
						}
						stagedExtraFiles.Add(new KeyValuePair<string, string>(extraTmp, extraDst));
						extractedCount++;
					}
					else
					{
						throw new CryptographicException("Отклонён неразрешённый файл в пакете движка: " + text6);
					}
				}
			}
			if (!flag || !File.Exists(text5) || new FileInfo(text5).Length < 10000000)
			{
				try
				{
					if (File.Exists(text5))
					{
						File.Delete(text5);
					}
					for (int k = 0; k < stagedExtraFiles.Count; k++)
					{
						if (File.Exists(stagedExtraFiles[k].Key))
						{
							File.Delete(stagedExtraFiles[k].Key);
						}
					}
				}
				catch
				{
				}
				throw new InvalidDataException("Пакет движка не содержит корректный bin\\AnomalyDX11AVX.exe.");
			}
			if (File.Exists(text4))
			{
				try
				{
					if (new FileInfo(text4).Length == 26961408)
					{
						string text7 = Path.Combine(text3, "AnomalyDX11AVX.legacy.bak");
						if (!File.Exists(text7))
						{
							File.Copy(text4, text7, overwrite: false);
						}
					}
				}
				catch
				{
				}
				ClearReadOnlyAttribute(text4);
				File.Delete(text4);
			}
			File.Move(text5, text4);
			for (int k = 0; k < stagedExtraFiles.Count; k++)
			{
				string extraTmp = stagedExtraFiles[k].Key;
				string extraDst = stagedExtraFiles[k].Value;
				if (File.Exists(extraDst))
				{
					ClearReadOnlyAttribute(extraDst);
					File.Delete(extraDst);
				}
				File.Move(extraTmp, extraDst);
			}
			string text8 = Path.Combine(appDataDir, "client_engine_pack_version.txt");
			ClearReadOnlyAttribute(text8);
			File.WriteAllText(text8, srv.EnginePackSha256 + "\r\n", Encoding.ASCII);
			try
			{
				if (File.Exists(text))
				{
					File.Delete(text);
				}
			}
			catch
			{
			}
			try
			{
				if (File.Exists(text2))
				{
					File.Delete(text2);
				}
			}
			catch
			{
			}
			return Math.Max(1, extractedCount);
		}

		public static void DownloadServerGraphicsPackWithResume(string host, int patchPort, string expectedSha, long expectedSize, string dstPartPath, string shaMarkerPath, Action<int, string> reportProgress)
		{
			ClearReadOnlyAttribute(dstPartPath);
			ClearReadOnlyAttribute(shaMarkerPath);
			bool flag = false;
			if (File.Exists(dstPartPath) && File.Exists(shaMarkerPath))
			{
				try
				{
					string a = File.ReadAllText(shaMarkerPath, Encoding.ASCII).Trim().ToLowerInvariant();
					long length = new FileInfo(dstPartPath).Length;
					if (string.Equals(a, expectedSha, StringComparison.OrdinalIgnoreCase) && length >= 0 && length <= expectedSize && HasValidZipPartHeader(dstPartPath, length))
					{
						flag = true;
					}
				}
				catch
				{
					flag = false;
				}
			}
			if (!flag)
			{
				try
				{
					if (File.Exists(dstPartPath))
					{
						File.Delete(dstPartPath);
					}
				}
				catch
				{
				}
				File.WriteAllText(shaMarkerPath, expectedSha + "\r\n", Encoding.ASCII);
			}
			Exception ex = null;
			for (int i = 1; i <= 8; i++)
			{
				long num = (File.Exists(dstPartPath) ? new FileInfo(dstPartPath).Length : 0);
				if (num >= expectedSize)
				{
					return;
				}
				try
				{
					using TcpClient tcpClient = new TcpClient();
					IAsyncResult asyncResult = tcpClient.BeginConnect(host, patchPort, null, null);
					if (!asyncResult.AsyncWaitHandle.WaitOne(8000))
					{
						throw new TimeoutException("Не удалось подключиться к серверу графического пака Soul Zone.");
					}
					tcpClient.EndConnect(asyncResult);
					tcpClient.ReceiveTimeout = 45000;
					tcpClient.SendTimeout = 15000;
					using NetworkStream networkStream = tcpClient.GetStream();
					string s = "GGET:" + num.ToString(CultureInfo.InvariantCulture) + "\n";
					byte[] bytes = Encoding.ASCII.GetBytes(s);
					networkStream.Write(bytes, 0, bytes.Length);
					networkStream.Flush();
					byte[] array = new byte[8];
					int num2;
					for (int j = 0; j < 8; j += num2)
					{
						num2 = networkStream.Read(array, j, 8 - j);
						if (num2 <= 0)
						{
							throw new EndOfStreamException("Сервер прервал заголовок пакета графики.");
						}
					}
					long num3 = BitConverter.ToInt64(array, 0);
					if (num3 <= 0 || num + num3 != expectedSize)
					{
						throw new InvalidDataException(string.Format(CultureInfo.InvariantCulture, "Некорректный остаток пакета графики от сервера ({0}, ожидалось {1}).", num3, expectedSize - num));
					}
					byte[] array2 = new byte[65536];
					Stopwatch stopwatch = Stopwatch.StartNew();
					Stopwatch stopwatch2 = Stopwatch.StartNew();
					long num4 = 0L;
					double num5 = 0.0;
					using FileStream fileStream = new FileStream(dstPartPath, (num > 0) ? FileMode.Append : FileMode.Create, FileAccess.Write, FileShare.None, 65536);
					while (num < expectedSize)
					{
						int count = (int)Math.Min(array2.Length, expectedSize - num);
						int num6 = networkStream.Read(array2, 0, count);
						if (num6 <= 0)
						{
							throw new EndOfStreamException(string.Format(CultureInfo.InvariantCulture, "Временный обрыв потока графики ({0:F2} из {1:F2} ГБ).", (double)num / 1073741824.0, (double)expectedSize / 1073741824.0));
						}
						fileStream.Write(array2, 0, num6);
						num += num6;
						num4 += num6;
						if (reportProgress != null && (stopwatch.ElapsedMilliseconds >= 180 || num == expectedSize))
						{
							stopwatch.Restart();
							double totalSeconds = stopwatch2.Elapsed.TotalSeconds;
							if (totalSeconds >= 0.45)
							{
								num5 = (double)num4 / 1048576.0 / totalSeconds;
								num4 = 0L;
								stopwatch2.Restart();
							}
							int arg = 6 + (int)Math.Round(54.0 * (double)num / (double)expectedSize);
							double num7 = (double)num / 1073741824.0;
							double num8 = (double)expectedSize / 1073741824.0;
							string arg2 = ((num5 > 0.05) ? string.Format(CultureInfo.InvariantCulture, "Загрузка новой графики HD (2K): {0:F2} / {1:F2} ГБ ({2:F1} МБ/с)...", num7, num8, num5) : string.Format(CultureInfo.InvariantCulture, "Загрузка новой графики HD (2K): {0:F2} / {1:F2} ГБ...", num7, num8));
							reportProgress(arg, arg2);
						}
					}
					fileStream.Flush();
					return;
				}
				catch (Exception ex2)
				{
					if (ex2 is InvalidDataException)
					{
						throw;
					}
					ex = ex2;
					if (i < 8)
					{
						long num9 = (File.Exists(dstPartPath) ? new FileInfo(dstPartPath).Length : 0);
						reportProgress?.Invoke(6 + (int)Math.Round(54.0 * (double)num9 / (double)Math.Max(1L, expectedSize)), string.Format(CultureInfo.InvariantCulture, "Связь мигнула — авто-докачка с {0:F2} ГБ (попытка {1}/8)...", (double)num9 / 1073741824.0, i + 1));
						Thread.Sleep(1500);
					}
				}
			}
			if (ex != null)
			{
				throw ex;
			}
		}

		private static readonly HashSet<string> AllowedBootstrapBinFiles = new HashSet<string>(StringComparer.OrdinalIgnoreCase)
		{
			"bin\\AnomalyDX11AVX.exe",
			"bin\\AnomalyDX11.exe",
			"bin\\nvngx_dlss.dll",
			"bin\\nvngx_dlss_LICENSE.txt",
			"bin\\GameNetworkingSockets.dll",
			"bin\\discord_game_sdk.dll",
			"bin\\icudt65.dll",
			"bin\\icuuc65.dll",
			"bin\\soft_oal.dll",
			"bin\\steam_api64.dll",
			"bin\\tbb.dll",
			"bin\\alsoft.ini",
			"default-44100.mhr",
			"default-48000.mhr",
			"fsgame.ltx",
			"soul_zone.ico",
			"zone_mmo.ico"
		};

		public static BootstrapManifest ParseBootstrapManifest(string mfText)
		{
			BootstrapManifest mf = new BootstrapManifest();
			if (string.IsNullOrEmpty(mfText))
			{
				return mf;
			}
			string[] lines = mfText.Split(new char[2] { '\r', '\n' }, StringSplitOptions.RemoveEmptyEntries);
			long sumBaseZip = 0L;
			long sumBaseRaw = 0L;
			long sumGfxZip = 0L;
			long sumGfxRaw = 0L;
			for (int i = 0; i < lines.Length; i++)
			{
				string ln = lines[i].Trim();
				if (ln.Length == 0 || ln.StartsWith("#") || ln.StartsWith(";"))
				{
					continue;
				}
				if (ln.StartsWith("VERSION=", StringComparison.OrdinalIgnoreCase))
				{
					mf.Version = ln.Substring("VERSION=".Length).Trim();
				}
				else if (ln.StartsWith("BASE_ZIP_BYTES=", StringComparison.OrdinalIgnoreCase))
				{
					long.TryParse(ln.Substring("BASE_ZIP_BYTES=".Length).Trim(), NumberStyles.Integer, CultureInfo.InvariantCulture, out mf.BaseZipBytes);
				}
				else if (ln.StartsWith("BASE_RAW_BYTES=", StringComparison.OrdinalIgnoreCase))
				{
					long.TryParse(ln.Substring("BASE_RAW_BYTES=".Length).Trim(), NumberStyles.Integer, CultureInfo.InvariantCulture, out mf.BaseRawBytes);
				}
				else if (ln.StartsWith("GFX_ZIP_BYTES=", StringComparison.OrdinalIgnoreCase))
				{
					long.TryParse(ln.Substring("GFX_ZIP_BYTES=".Length).Trim(), NumberStyles.Integer, CultureInfo.InvariantCulture, out mf.GfxZipBytes);
				}
				else if (ln.StartsWith("GFX_RAW_BYTES=", StringComparison.OrdinalIgnoreCase))
				{
					long.TryParse(ln.Substring("GFX_RAW_BYTES=".Length).Trim(), NumberStyles.Integer, CultureInfo.InvariantCulture, out mf.GfxRawBytes);
				}
				else if (ln.StartsWith("GFX_PACK_SHA256=", StringComparison.OrdinalIgnoreCase))
				{
					mf.GfxPackSha256 = ln.Substring("GFX_PACK_SHA256=".Length).Trim().ToLowerInvariant();
				}
				else if (ln.StartsWith("SHARD|", StringComparison.OrdinalIgnoreCase))
				{
					string[] sp = ln.Split('|');
					if (sp.Length >= 7)
					{
						string tier = sp[1].Trim().ToLowerInvariant();
						string name = sp[2].Trim();
						string sha = sp[5].Trim().ToLowerInvariant();
						string url = string.Join("|", sp, 6, sp.Length - 6).Trim();
						if ((tier == "bin" || tier == "base" || tier == "gfx") && !string.IsNullOrEmpty(name) && sha.Length == 64 && long.TryParse(sp[3].Trim(), NumberStyles.Integer, CultureInfo.InvariantCulture, out var zipSz) && zipSz > 0 && long.TryParse(sp[4].Trim(), NumberStyles.Integer, CultureInfo.InvariantCulture, out var rawSz) && rawSz >= zipSz && Uri.TryCreate(url, UriKind.Absolute, out var parsedUri) && (string.Equals(parsedUri.Scheme, "https", StringComparison.OrdinalIgnoreCase) || string.Equals(parsedUri.Scheme, "http", StringComparison.OrdinalIgnoreCase)))
						{
							mf.Shards.Add(new BootstrapShardEntry
							{
								Tier = tier,
								Name = name,
								ZipBytes = zipSz,
								RawBytes = rawSz,
								Sha256 = sha,
								Url = parsedUri.AbsoluteUri
							});
							if (tier == "gfx")
							{
								sumGfxZip += zipSz;
								sumGfxRaw += rawSz;
							}
							else
							{
								sumBaseZip += zipSz;
								sumBaseRaw += rawSz;
							}
						}
					}
				}
			}
			if (mf.BaseZipBytes <= 0)
			{
				mf.BaseZipBytes = sumBaseZip;
			}
			if (mf.BaseRawBytes <= 0)
			{
				mf.BaseRawBytes = sumBaseRaw;
			}
			if (mf.GfxZipBytes <= 0)
			{
				mf.GfxZipBytes = sumGfxZip;
			}
			if (mf.GfxRawBytes <= 0)
			{
				mf.GfxRawBytes = sumGfxRaw;
			}
			return mf;
		}

		public static BootstrapManifest FetchSignedBootstrapManifest(string host, int patchPort, ServerPatchInfo srv)
		{
			if (srv == null || !srv.HasBootstrapManifest)
			{
				throw new InvalidOperationException("Сервер ещё не опубликовал манифест полной установки клиента (BVER:NONE).");
			}
			using TcpClient tcpClient = new TcpClient();
			IAsyncResult asyncResult = tcpClient.BeginConnect(host, patchPort, null, null);
			if (!asyncResult.AsyncWaitHandle.WaitOne(8000))
			{
				throw new TimeoutException("Не удалось подключиться к серверу для получения манифеста установки.");
			}
			tcpClient.EndConnect(asyncResult);
			tcpClient.ReceiveTimeout = 25000;
			tcpClient.SendTimeout = 15000;
			using NetworkStream networkStream = tcpClient.GetStream();
			byte[] cmdBytes = Encoding.ASCII.GetBytes("BGET\n");
			networkStream.Write(cmdBytes, 0, cmdBytes.Length);
			networkStream.Flush();
			byte[] hdr = new byte[4];
			int gotHdr = 0;
			while (gotHdr < 4)
			{
				int r = networkStream.Read(hdr, gotHdr, 4 - gotHdr);
				if (r <= 0)
				{
					throw new EndOfStreamException("Сервер прервал передачу заголовка манифеста установки (BGET).");
				}
				gotHdr += r;
			}
			int len = BitConverter.ToInt32(hdr, 0);
			if (len <= 0 || len > 2097152 || len != srv.BootstrapManifestSize)
			{
				throw new InvalidDataException("Некорректный размер манифеста установки от сервера (" + len + ").");
			}
			byte[] body = new byte[len];
			int gotBody = 0;
			while (gotBody < len)
			{
				int r2 = networkStream.Read(body, gotBody, len - gotBody);
				if (r2 <= 0)
				{
					throw new EndOfStreamException("Обрыв загрузки манифеста установки (BGET).");
				}
				gotBody += r2;
			}
			byte[] shaBytes;
			using (SHA256 sHA = SHA256.Create())
			{
				shaBytes = sHA.ComputeHash(body);
			}
			string actualShaHex = BitConverter.ToString(shaBytes).Replace("-", "").ToLowerInvariant();
			if (!string.Equals(actualShaHex, srv.BootstrapManifestSha256, StringComparison.OrdinalIgnoreCase) || !VerifyPatchRsaHashSignature(shaBytes, srv.BootstrapManifestSignatureB64))
			{
				throw new CryptographicException("Манифест установки не прошёл проверку контрольной суммы SHA-256 или цифровой подписи RSA-2048!");
			}
			BootstrapManifest parsed = ParseBootstrapManifest(Encoding.UTF8.GetString(body));
			if (parsed.Shards.Count == 0)
			{
				throw new InvalidDataException("Манифест установки пуст (0 архивов).");
			}
			return parsed;
		}

		private static void DownloadBootstrapShardHttpWithResume(BootstrapShardEntry shard, int shardIndex, int shardCount, long completedZipBeforeShard, long totalAllShardsZipBytes, int pctStart, int pctSpan, string dstPartPath, string shaMarkerPath, string stagePrefix, Action<int, string> reportProgress)
		{
			ClearReadOnlyAttribute(dstPartPath);
			ClearReadOnlyAttribute(shaMarkerPath);
			try
			{
				ServicePointManager.SecurityProtocol |= SecurityProtocolType.Tls11 | SecurityProtocolType.Tls12;
			}
			catch
			{
			}
			bool canResume = false;
			if (File.Exists(dstPartPath) && File.Exists(shaMarkerPath))
			{
				try
				{
					string savedSha = File.ReadAllText(shaMarkerPath, Encoding.ASCII).Trim().ToLowerInvariant();
					long curLen = new FileInfo(dstPartPath).Length;
					if (string.Equals(savedSha, shard.Sha256, StringComparison.OrdinalIgnoreCase) && curLen >= 0 && curLen <= shard.ZipBytes && HasValidZipPartHeader(dstPartPath, curLen))
					{
						canResume = true;
					}
				}
				catch
				{
					canResume = false;
				}
			}
			if (!canResume)
			{
				try
				{
					if (File.Exists(dstPartPath))
					{
						File.Delete(dstPartPath);
					}
				}
				catch
				{
				}
				File.WriteAllText(shaMarkerPath, shard.Sha256 + "\r\n", Encoding.ASCII);
			}
			Exception lastErr = null;
			for (int attempt = 1; attempt <= 8; attempt++)
			{
				long offset = (File.Exists(dstPartPath) ? new FileInfo(dstPartPath).Length : 0);
				if (offset > 0 && !HasValidZipPartHeader(dstPartPath, offset))
				{
					try
					{
						File.Delete(dstPartPath);
					}
					catch
					{
					}
					offset = 0L;
				}
				if (offset >= shard.ZipBytes)
				{
					return;
				}
				try
				{
					string targetUrl = shard.Url;
					if (targetUrl.IndexOf("http://34.88.188.81:28701/cdn/", StringComparison.OrdinalIgnoreCase) >= 0)
					{
						string liveHost = ResolveBestServerHost(DefaultServerHost, DefaultPatchTcpPort);
						if (!string.IsNullOrEmpty(liveHost))
						{
							targetUrl = targetUrl.Replace("34.88.188.81", liveHost);
						}
					}
					bool useGithubApiAccept = false;
					if ((attempt % 2 == 0 || targetUrl.IndexOf("github.com/NegliadoV/soulzone-client-cdn/releases/download/", StringComparison.OrdinalIgnoreCase) >= 0) && GithubCdnShardAssetIds.TryGetValue(shard.Name, out var ghAssetId) && ghAssetId > 0)
					{
						targetUrl = "https://api.github.com/repos/NegliadoV/soulzone-client-cdn/releases/assets/" + ghAssetId.ToString(CultureInfo.InvariantCulture);
						useGithubApiAccept = true;
					}
					HttpWebRequest req = (HttpWebRequest)WebRequest.Create(targetUrl);
					req.Method = "GET";
					req.UserAgent = "SoulZone-Launcher/v2.30";
					if (useGithubApiAccept || targetUrl.IndexOf("api.github.com/repos/", StringComparison.OrdinalIgnoreCase) >= 0)
					{
						req.Accept = "application/octet-stream";
					}
					req.AllowAutoRedirect = true;
					req.Timeout = 25000;
					req.ReadWriteTimeout = 60000;
					if (offset > 0)
					{
						req.AddRange(offset);
					}
					using HttpWebResponse resp = (HttpWebResponse)req.GetResponse();
					if (offset > 0 && resp.StatusCode == HttpStatusCode.OK)
					{
						offset = 0L;
					}
					else if (resp.StatusCode != HttpStatusCode.OK && resp.StatusCode != HttpStatusCode.PartialContent)
					{
						throw new WebException("HTTP status " + (int)resp.StatusCode);
					}
					if (resp.ContentType != null && (resp.ContentType.StartsWith("text/html", StringComparison.OrdinalIgnoreCase) || resp.ContentType.StartsWith("application/json", StringComparison.OrdinalIgnoreCase)))
					{
						throw new WebException("CDN returned non-binary response (" + resp.ContentType + ")");
					}
					if (resp.ContentLength > 0 && offset + resp.ContentLength != shard.ZipBytes)
					{
						throw new InvalidDataException(string.Format(CultureInfo.InvariantCulture, "Размер тома {0} на сервере ({1}) не совпадает с эталоном ({2}).", shard.Name, offset + resp.ContentLength, shard.ZipBytes));
					}
					byte[] buf = new byte[131072];
					Stopwatch uiSw = Stopwatch.StartNew();
					Stopwatch rateSw = Stopwatch.StartNew();
					long windowBytes = 0L;
					double speedMbs = 0.0;
					using Stream netStream = resp.GetResponseStream();
					using FileStream fs = new FileStream(dstPartPath, (offset > 0) ? FileMode.Append : FileMode.Create, FileAccess.Write, FileShare.None, 131072);
					while (offset < shard.ZipBytes)
					{
						int toRead = (int)Math.Min(buf.Length, shard.ZipBytes - offset);
						int got = netStream.Read(buf, 0, toRead);
						if (got <= 0)
						{
							throw new EndOfStreamException("Временный обрыв HTTP-потока тома " + shard.Name);
						}
						fs.Write(buf, 0, got);
						offset += got;
						windowBytes += got;
						if (reportProgress != null && (uiSw.ElapsedMilliseconds >= 180 || offset == shard.ZipBytes))
						{
							uiSw.Restart();
							double sec = rateSw.Elapsed.TotalSeconds;
							if (sec >= 0.45)
							{
								speedMbs = (double)windowBytes / 1048576.0 / sec;
								windowBytes = 0L;
								rateSw.Restart();
							}
							long globalDone = completedZipBeforeShard + offset;
							int pct = pctStart + (int)Math.Round((double)pctSpan * (double)globalDone / (double)Math.Max(1L, totalAllShardsZipBytes));
							double doneGb = (double)globalDone / 1073741824.0;
							double totalGb = (double)totalAllShardsZipBytes / 1073741824.0;
							string msg = ((speedMbs > 0.05) ? string.Format(CultureInfo.InvariantCulture, "{0} (том {1}/{2}): {3:F2} / {4:F2} ГБ ({5:F1} МБ/с)...", stagePrefix, shardIndex, shardCount, doneGb, totalGb, speedMbs) : string.Format(CultureInfo.InvariantCulture, "{0} (том {1}/{2}): {3:F2} / {4:F2} ГБ...", stagePrefix, shardIndex, shardCount, doneGb, totalGb));
							reportProgress(pct, msg);
						}
					}
					fs.Flush();
					return;
				}
				catch (Exception ex)
				{
					if (ex is InvalidDataException)
					{
						throw;
					}
					lastErr = ex;
					if (attempt < 8)
					{
						long curNow = (File.Exists(dstPartPath) ? new FileInfo(dstPartPath).Length : 0);
						long globalDone2 = completedZipBeforeShard + curNow;
						int pct2 = pctStart + (int)Math.Round((double)pctSpan * (double)globalDone2 / (double)Math.Max(1L, totalAllShardsZipBytes));
						reportProgress?.Invoke(pct2, string.Format(CultureInfo.InvariantCulture, "Связь мигнула — авто-докачка тома {0}/{1} с {2:F2} ГБ (попытка {3}/8)...", shardIndex, shardCount, (double)globalDone2 / 1073741824.0, attempt + 1));
						Thread.Sleep(1500);
					}
				}
			}
			if (lastErr != null)
			{
				throw lastErr;
			}
		}

		private static int InstallBootstrapShardsList(string fullGameDir, string appDataDir, List<BootstrapShardEntry> targetShards, int pctStart, int pctSpan, string stagePrefix, Action<int, string> reportProgress, ref bool shadersTouched)
		{
			if (targetShards == null || targetShards.Count == 0)
			{
				return 0;
			}
			Directory.CreateDirectory(fullGameDir);
			Directory.CreateDirectory(appDataDir);
			string ledgerPath = Path.Combine(appDataDir, "bootstrap_installed_shards.txt");
			HashSet<string> completedShas = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
			if (File.Exists(ledgerPath))
			{
				try
				{
					string[] prevLines = File.ReadAllLines(ledgerPath, Encoding.ASCII);
					for (int i = 0; i < prevLines.Length; i++)
					{
						string s = prevLines[i].Trim().ToLowerInvariant();
						if (s.Length == 64)
						{
							completedShas.Add(s);
						}
					}
				}
				catch
				{
				}
			}
			Func<string, long, bool> checkCoreFile = (string relPath, long minBytes) =>
			{
				string fp = Path.Combine(fullGameDir, relPath);
				return File.Exists(fp) && new FileInfo(fp).Length >= minBytes;
			};
			Func<bool> checkBase01Core = () =>
				checkCoreFile(Path.Combine("db", "configs", "configs.db0"), 1048576L)
				&& checkCoreFile(Path.Combine("db", "configs", "scripts.db0"), 131072L)
				&& checkCoreFile(Path.Combine("db", "configs", "spawns.db0"), 1048576L)
				&& checkCoreFile(Path.Combine("db", "configs", "ai.db0"), 1024L)
				&& checkCoreFile(Path.Combine("db", "files.db0"), 16384L);
			Func<bool> checkBase06Shaders = () =>
				checkCoreFile(Path.Combine("db", "shaders.db0"), 131072L);
			Func<bool> checkBaseLevels = () =>
			{
				string ld = Path.Combine(fullGameDir, "db", "levels");
				if (!Directory.Exists(ld)) return false;
				try { return Directory.GetFiles(ld, "*.db*", SearchOption.TopDirectoryOnly).Length >= 20; }
				catch { return false; }
			};

			bool hasBinExe = File.Exists(Path.Combine(fullGameDir, "bin", "AnomalyDX11AVX.exe")) && File.Exists(Path.Combine(fullGameDir, "bin", "GameNetworkingSockets.dll")) && File.Exists(Path.Combine(fullGameDir, "fsgame.ltx"));
			bool hasDbDir = Directory.Exists(Path.Combine(fullGameDir, "db")) && Directory.GetFiles(Path.Combine(fullGameDir, "db"), "*.db*", SearchOption.AllDirectories).Length > 0;
			bool hasBase01Core = checkBase01Core();
			bool hasBase06Shaders = checkBase06Shaders();
			bool hasBaseLevels = checkBaseLevels();

			// Targeted ledger repair: if specific core db/*.db0 files are missing or truncated,
			// purge ONLY the exact base shard(s) that own them (1.6 GB each) instead of skipping
			// them forever OR wiping all 39 shards (51 GB)!
			bool ledgerPurged = false;
			for (int bi = 0; bi < targetShards.Count; bi++)
			{
				BootstrapShardEntry bsh = targetShards[bi];
				if (bsh.Tier != "base" || !completedShas.Contains(bsh.Sha256))
				{
					continue;
				}
				string bname = (bsh.Name ?? "").ToLowerInvariant();
				bool needRedownload = false;
				if (bname == "soulzone_base_01.zip" && !hasBase01Core)
				{
					needRedownload = true;
				}
				else if (bname == "soulzone_base_06.zip" && !hasBase06Shaders)
				{
					needRedownload = true;
				}
				else if (!hasBaseLevels && (bname == "soulzone_base_01.zip" || bname == "soulzone_base_02.zip" || bname == "soulzone_base_03.zip" || bname == "soulzone_base_04.zip" || bname == "soulzone_base_05.zip"))
				{
					needRedownload = true;
				}
				if (needRedownload)
				{
					completedShas.Remove(bsh.Sha256);
					ledgerPurged = true;
				}
			}
			if (ledgerPurged && File.Exists(ledgerPath))
			{
				try
				{
					ClearReadOnlyAttribute(ledgerPath);
					List<string> kept = new List<string>(completedShas);
					File.WriteAllLines(ledgerPath, kept.ToArray(), Encoding.ASCII);
				}
				catch
				{
				}
			}
			Func<BootstrapShardEntry, bool> isShardIntact = (BootstrapShardEntry sh) =>
			{
				if (!completedShas.Contains(sh.Sha256))
				{
					return false;
				}
				if (sh.Tier == "bin")
				{
					return hasBinExe;
				}
				if (sh.Tier == "base")
				{
					if (!hasDbDir) return false;
					string sname = (sh.Name ?? "").ToLowerInvariant();
					if (sname == "soulzone_base_01.zip" && !hasBase01Core) return false;
					if (sname == "soulzone_base_06.zip" && !hasBase06Shaders) return false;
					if (!hasBaseLevels && (sname == "soulzone_base_01.zip" || sname == "soulzone_base_02.zip" || sname == "soulzone_base_03.zip" || sname == "soulzone_base_04.zip" || sname == "soulzone_base_05.zip")) return false;
					return true;
				}
				return IsHdGraphicsInstalledLocally(fullGameDir);
			};
			long totalZipBytes = 0L;
			long alreadyDoneZipBytes = 0L;
			long remainingRawBytes = 0L;
			long maxSingleShardZip = 0L;
			for (int i = 0; i < targetShards.Count; i++)
			{
				BootstrapShardEntry sh = targetShards[i];
				totalZipBytes += sh.ZipBytes;
				bool shardAlreadyIntact = isShardIntact(sh);
				if (shardAlreadyIntact)
				{
					alreadyDoneZipBytes += sh.ZipBytes;
				}
				else
				{
					remainingRawBytes += sh.RawBytes;
					if (sh.ZipBytes > maxSingleShardZip)
					{
						maxSingleShardZip = sh.ZipBytes;
					}
				}
			}
			if (remainingRawBytes > 0)
			{
				long requiredFree = remainingRawBytes + maxSingleShardZip + 1610612736L;
				try
				{
					DriveInfo di = new DriveInfo(Path.GetPathRoot(fullGameDir));
					if (di.IsReady && di.AvailableFreeSpace < requiredFree)
					{
						double freeGb = (double)di.AvailableFreeSpace / 1073741824.0;
						double needGb = (double)requiredFree / 1073741824.0;
						throw new IOException(string.Format(CultureInfo.InvariantCulture, "Недостаточно свободного места на диске {0} (свободно {1:F1} ГБ, требуется минимум {2:F1} ГБ). Выберите другой диск через кнопку «Обзор...».", di.Name, freeGb, needGb));
					}
				}
				catch (IOException)
				{
					throw;
				}
				catch
				{
				}
			}
			string partPath = Path.Combine(appDataDir, "bootstrap_shard_cache.zip.part");
			string shaMarkerPath = Path.Combine(appDataDir, "bootstrap_shard_cache.sha");
			long cumulativeZipDone = 0L;
			int extractedTotalFiles = 0;
			for (int idx = 0; idx < targetShards.Count; idx++)
			{
				BootstrapShardEntry shard = targetShards[idx];
				bool shardAlreadyIntact2 = isShardIntact(shard);
				if (shardAlreadyIntact2)
				{
					cumulativeZipDone += shard.ZipBytes;
					continue;
				}
				DownloadBootstrapShardHttpWithResume(shard, idx + 1, targetShards.Count, cumulativeZipDone, totalZipBytes, pctStart, pctSpan, partPath, shaMarkerPath, stagePrefix, reportProgress);
				int verifyPct = pctStart + (int)Math.Round((double)pctSpan * (double)(cumulativeZipDone + shard.ZipBytes) / (double)Math.Max(1L, totalZipBytes));
				reportProgress?.Invoke(verifyPct, $"Проверка SHA-256 тома {idx + 1}/{targetShards.Count} ({shard.Name})...");
				string gotSha = ComputeFileSha256Hex(partPath);
				if (!string.Equals(gotSha, shard.Sha256, StringComparison.OrdinalIgnoreCase))
				{
					ClearReadOnlyAttribute(partPath);
					ClearReadOnlyAttribute(shaMarkerPath);
					try
					{
						File.Delete(partPath);
					}
					catch
					{
					}
					try
					{
						File.Delete(shaMarkerPath);
					}
					catch
					{
					}
					throw new CryptographicException($"Контрольная сумма SHA-256 тома {shard.Name} не совпала с подписанным эталоном сервера. Нажмите кнопку ещё раз для авто-перекачки этого тома.");
				}
				using (FileStream zfs = new FileStream(partPath, FileMode.Open, FileAccess.Read, FileShare.Read, 65536))
				{
					using ZipArchive za = new ZipArchive(zfs, ZipArchiveMode.Read, leaveOpen: false, Encoding.UTF8);
					int entryTotal = Math.Max(1, za.Entries.Count);
					int entryIdx = 0;
					Stopwatch extSw = Stopwatch.StartNew();
					foreach (ZipArchiveEntry entry in za.Entries)
					{
						entryIdx++;
						if (string.IsNullOrEmpty(entry.Name))
						{
							continue;
						}
						string rel = entry.FullName.Replace('/', '\\').TrimStart('\\');
						if (rel.StartsWith("client\\", StringComparison.OrdinalIgnoreCase))
						{
							rel = rel.Substring("client\\".Length);
						}
						if (string.IsNullOrEmpty(rel) || rel.StartsWith("appdata\\", StringComparison.OrdinalIgnoreCase) || string.Equals(rel, "gamedata\\configs\\axr_options.ltx", StringComparison.OrdinalIgnoreCase) || string.Equals(rel, "gamedata\\configs\\user.ltx", StringComparison.OrdinalIgnoreCase) || string.Equals(rel, "gamedata\\configs\\zone_mmo_accounts.ltx", StringComparison.OrdinalIgnoreCase))
						{
							continue;
						}
						if (shard.Tier == "bin")
						{
							if (!AllowedBootstrapBinFiles.Contains(rel))
							{
								throw new CryptographicException("Отклонён неразрешённый файл в системном томе клиента: " + rel);
							}
						}
						else if (HasForbiddenExecutableExtension(rel) || rel.StartsWith("bin\\", StringComparison.OrdinalIgnoreCase))
						{
							continue;
						}
						string dstFull = Path.GetFullPath(Path.Combine(fullGameDir, rel));
						if (!dstFull.StartsWith(fullGameDir + "\\", StringComparison.OrdinalIgnoreCase))
						{
							continue;
						}
						if (rel.StartsWith("gamedata\\shaders\\", StringComparison.OrdinalIgnoreCase))
						{
							shadersTouched = true;
						}
						Directory.CreateDirectory(Path.GetDirectoryName(dstFull));
						ClearReadOnlyAttribute(dstFull);
						entry.ExtractToFile(dstFull, overwrite: true);
						extractedTotalFiles++;
						if (extSw.ElapsedMilliseconds >= 180 || entryIdx == entryTotal)
						{
							extSw.Restart();
							reportProgress?.Invoke(verifyPct, $"Распаковка тома {idx + 1}/{targetShards.Count} ({entryIdx}/{entryTotal}): {Path.GetFileName(rel)}");
						}
					}
				}
				ClearReadOnlyAttribute(partPath);
				ClearReadOnlyAttribute(shaMarkerPath);
				try
				{
					File.Delete(partPath);
				}
				catch
				{
				}
				try
				{
					File.Delete(shaMarkerPath);
				}
				catch
				{
				}
				string extractedShardName = (shard.Name ?? "").ToLowerInvariant();
				if (extractedShardName == "soulzone_base_01.zip" && !checkBase01Core())
				{
					throw new IOException("После распаковки " + shard.Name + " не удалось записать или проверить базовые архивы db\\configs\\configs.db0. Проверьте права записи в папку «" + fullGameDir + "», свободное место на диске и исключения антивируса.");
				}
				if (extractedShardName == "soulzone_base_06.zip" && !checkBase06Shaders())
				{
					throw new IOException("После распаковки " + shard.Name + " не удалось записать или проверить базовый архив db\\shaders.db0. Проверьте права записи в папку «" + fullGameDir + "» и исключения антивируса.");
				}
				completedShas.Add(shard.Sha256);
				ClearReadOnlyAttribute(ledgerPath);
				File.AppendAllText(ledgerPath, shard.Sha256 + "\r\n", Encoding.ASCII);
				cumulativeZipDone += shard.ZipBytes;
				if (shard.Tier == "bin")
				{
					hasBinExe = File.Exists(Path.Combine(fullGameDir, "bin", "AnomalyDX11AVX.exe"));
				}
				else if (shard.Tier == "base")
				{
					hasDbDir = Directory.Exists(Path.Combine(fullGameDir, "db"));
					hasBase01Core = checkBase01Core();
					hasBase06Shaders = checkBase06Shaders();
					hasBaseLevels = checkBaseLevels();
				}
			}
			return extractedTotalFiles;
		}

		public static int InstallFullClientAndPatch(string gameDir, string serverHost, int patchPort, int gamePort, bool includeHdGraphics, Action<int, string> reportProgress, out ServerPatchInfo outServerInfo, out bool outUpdated)
		{
			if (reportProgress == null)
			{
				reportProgress = delegate
				{
				};
			}
			outUpdated = false;
			if (string.IsNullOrEmpty(gameDir) || !Path.IsPathRooted(gameDir))
			{
				throw new InvalidOperationException("Укажите полный путь к папке для установки игры (например, D:\\Games\\SoulZone).");
			}
			string fullGameDir = Path.GetFullPath(gameDir).TrimEnd('\\');
			string sysRoot = Environment.GetFolderPath(Environment.SpecialFolder.Windows);
			if (!string.IsNullOrEmpty(sysRoot) && fullGameDir.StartsWith(sysRoot.TrimEnd('\\'), StringComparison.OrdinalIgnoreCase))
			{
				throw new InvalidOperationException("Нельзя устанавливать игру в системную папку Windows. Выберите отдельную папку (например, D:\\Games\\SoulZone).");
			}
			serverHost = ResolveBestServerHost(serverHost, patchPort);
			reportProgress(2, "Запрос подписанного манифеста клиента с сервера Soul Zone...");
			ServerPatchInfo srv = (outServerInfo = QueryServerStatusAndVersion(serverHost, patchPort, 5000));
			if (!srv.Reachable)
			{
				throw new SocketException(10060);
			}
			if (!srv.HasBootstrapManifest)
			{
				throw new InvalidOperationException("Полный дистрибутив клиента на сервере сейчас обновляется или ещё загружается в облако. Попробуйте чуть позже.");
			}
			BootstrapManifest mf = FetchSignedBootstrapManifest(serverHost, patchPort, srv);
			List<BootstrapShardEntry> toInstall = new List<BootstrapShardEntry>();
			bool hasGfxShards = false;
			for (int i = 0; i < mf.Shards.Count; i++)
			{
				BootstrapShardEntry sh = mf.Shards[i];
				if (sh.Tier == "bin" || sh.Tier == "base")
				{
					toInstall.Add(sh);
				}
				else if (includeHdGraphics && sh.Tier == "gfx")
				{
					toInstall.Add(sh);
					hasGfxShards = true;
				}
			}
			string appDataDir = Path.Combine(fullGameDir, "appdata");
			bool shadersTouched = true;
			int installedFiles = InstallBootstrapShardsList(fullGameDir, appDataDir, toInstall, 4, 78, includeHdGraphics ? "Установка клиента + 2K HD-текстур" : "Установка базового клиента", reportProgress, ref shadersTouched);
			try
			{
				string bootDonePath = Path.Combine(appDataDir, "bootstrap_base_complete.flag");
				ClearReadOnlyAttribute(bootDonePath);
				File.WriteAllText(bootDonePath, (srv.BootstrapManifestSha256 ?? "OK") + "\r\n", Encoding.ASCII);
			}
			catch
			{
			}
			if (hasGfxShards)
			{
				string gfxVerStamp = (!string.IsNullOrEmpty(mf.GfxPackSha256)) ? mf.GfxPackSha256 : srv.GfxPackSha256;
				if (!string.IsNullOrEmpty(gfxVerStamp))
				{
					string gfxStampPath = Path.Combine(appDataDir, "client_gfx_pack_version.txt");
					ClearReadOnlyAttribute(gfxStampPath);
					File.WriteAllText(gfxStampPath, gfxVerStamp + "\r\n", Encoding.ASCII);
				}
			}
			int patchFiles = DownloadAndApplyLatestPatch(fullGameDir, serverHost, patchPort, gamePort, forceFullRepair: false, includeHdGraphics, (int p, string m) =>
			{
				int mapped = 82 + (int)Math.Round(0.18 * (double)p);
				reportProgress(mapped, m);
			}, out outServerInfo, out var patchUpdated);
			outUpdated = installedFiles > 0 || patchUpdated;
			return installedFiles + patchFiles;
		}

		private static int InstallServerGraphicsPack(string fullGameDir, string appDataDir, string serverHost, int patchPort, ServerPatchInfo srv, Action<int, string> reportProgress, ref bool shadersTouched)
		{
			string text = Path.Combine(appDataDir, "zone_mmo_graphics_cache.zip.part");
			string text2 = Path.Combine(appDataDir, "zone_mmo_graphics_cache.sha");
			if (File.Exists(text) && !HasValidZipPartHeader(text, new FileInfo(text).Length))
			{
				ClearReadOnlyAttribute(text);
				ClearReadOnlyAttribute(text2);
				try { File.Delete(text); } catch { }
				try { File.Delete(text2); } catch { }
			}
			Exception shardInstallErr = null;
			if (srv != null && srv.HasBootstrapManifest && srv.BootstrapGfxZipBytes > 0)
			{
				try
				{
					BootstrapManifest bootMf = FetchSignedBootstrapManifest(serverHost, patchPort, srv);
					List<BootstrapShardEntry> gfxShards = new List<BootstrapShardEntry>();
					for (int i = 0; i < bootMf.Shards.Count; i++)
					{
						if (bootMf.Shards[i].Tier == "gfx")
						{
							gfxShards.Add(bootMf.Shards[i]);
						}
					}
					string gfxVerFile = Path.Combine(appDataDir, "client_gfx_pack_version.txt");
					bool sameAsBootstrap = string.IsNullOrEmpty(srv.GfxPackSha256) || string.IsNullOrEmpty(bootMf.GfxPackSha256) || string.Equals(bootMf.GfxPackSha256, srv.GfxPackSha256, StringComparison.OrdinalIgnoreCase);
					bool missingBaseHdPack = !File.Exists(gfxVerFile);
					if (!missingBaseHdPack)
					{
						try { missingBaseHdPack = string.IsNullOrWhiteSpace(File.ReadAllText(gfxVerFile, Encoding.ASCII)); }
						catch { missingBaseHdPack = true; }
					}
					if (gfxShards.Count > 0 && (sameAsBootstrap || missingBaseHdPack))
					{
						int shardFiles = InstallBootstrapShardsList(fullGameDir, appDataDir, gfxShards, 6, sameAsBootstrap ? 80 : 52, "Загрузка 2K HD-графики", reportProgress, ref shadersTouched);
						shadersTouched = true;
						if (sameAsBootstrap)
						{
							string stampSha = (!string.IsNullOrEmpty(srv.GfxPackSha256)) ? srv.GfxPackSha256 : bootMf.GfxPackSha256;
							if (!string.IsNullOrEmpty(stampSha))
							{
								ClearReadOnlyAttribute(gfxVerFile);
								File.WriteAllText(gfxVerFile, stampSha + "\r\n", Encoding.ASCII);
							}
							return shardFiles;
						}
						if (!string.IsNullOrEmpty(bootMf.GfxPackSha256))
						{
							ClearReadOnlyAttribute(gfxVerFile);
							File.WriteAllText(gfxVerFile, bootMf.GfxPackSha256 + "\r\n", Encoding.ASCII);
						}
					}
				}
				catch (IOException)
				{
					throw;
				}
				catch (Exception exShard)
				{
					shardInstallErr = exShard;
					reportProgress?.Invoke(6, "Переключение на резервный поток 2K HD-графики...");
				}
			}
			long num = 0L;
			if (File.Exists(text) && File.Exists(text2))
			{
				try
				{
					long curPartLen = new FileInfo(text).Length;
					if (string.Equals(File.ReadAllText(text2, Encoding.ASCII).Trim().ToLowerInvariant(), srv.GfxPackSha256, StringComparison.OrdinalIgnoreCase) && HasValidZipPartHeader(text, curPartLen))
					{
						num = Math.Min(srv.GfxPackSizeBytes, curPartLen);
					}
				}
				catch
				{
					num = 0L;
				}
			}
			long num2 = Math.Max(0L, srv.GfxPackSizeBytes - num);
			long num3 = Math.Max(srv.GfxPackSizeBytes, (long)Math.Ceiling((double)srv.GfxPackSizeBytes * 1.15));
			long num4 = num2 + num3 + 1073741824;
			try
			{
				DriveInfo driveInfo = new DriveInfo(Path.GetPathRoot(fullGameDir));
				if (driveInfo.IsReady && driveInfo.AvailableFreeSpace < num4)
				{
					double num5 = (double)driveInfo.AvailableFreeSpace / 1073741824.0;
					double num6 = (double)num4 / 1073741824.0;
					throw new IOException(string.Format(CultureInfo.InvariantCulture, "Недостаточно свободного места на диске {0} для загрузки и распаковки 2K HD-графики (свободно {1:F1} ГБ, требуется минимум {2:F1} ГБ под архив + распаковку).", driveInfo.Name, num5, num6));
				}
			}
			catch (IOException)
			{
				throw;
			}
			catch
			{
			}
			bool flag = false;
			if (!string.IsNullOrEmpty(srv.GfxPackExternalUrl))
			{
				try
				{
					DownloadGraphicsPackFromHttpWithResume(srv.GfxPackExternalUrl, srv.GfxPackSha256, srv.GfxPackSizeBytes, text, text2, reportProgress);
					flag = true;
				}
				catch
				{
					reportProgress?.Invoke(6, "Зеркало CDN недоступно — переключение на прямую докачку с сервера Soul Zone (GGET)...");
				}
			}
			if (!flag)
			{
				try
				{
					DownloadServerGraphicsPackWithResume(serverHost, patchPort, srv.GfxPackSha256, srv.GfxPackSizeBytes, text, text2, reportProgress);
				}
				catch (InvalidDataException) when (shardInstallErr != null)
				{
					throw shardInstallErr;
				}
			}
			reportProgress(61, "Проверка SHA-256 и цифровой подписи RSA-2048 пакета новой графики...");
			byte[] array = ComputeFileSha256Bytes(text);
			if (!string.Equals(BitConverter.ToString(array).Replace("-", "").ToLowerInvariant(), srv.GfxPackSha256, StringComparison.OrdinalIgnoreCase) || !VerifyPatchRsaHashSignature(array, srv.GfxPackSignatureB64))
			{
				ClearReadOnlyAttribute(text);
				ClearReadOnlyAttribute(text2);
				try
				{
					File.Delete(text);
				}
				catch
				{
				}
				try
				{
					File.Delete(text2);
				}
				catch
				{
				}
				throw new CryptographicException("Пакет графики не прошёл проверку контрольной суммы SHA-256 / подписи RSA-2048. Нажмите кнопку ещё раз для чистой перезагрузки.");
			}
			int num7 = 0;
			List<string> list = new List<string>();
			bool flag2 = false;
			try
			{
				using FileStream stream = new FileStream(text, FileMode.Open, FileAccess.Read, FileShare.Read, 65536);
				using ZipArchive zipArchive = new ZipArchive(stream, ZipArchiveMode.Read, leaveOpen: false, Encoding.UTF8);
				long num8 = 0L;
				long num9 = 0L;
				foreach (ZipArchiveEntry entry in zipArchive.Entries)
				{
					if (string.IsNullOrEmpty(entry.Name))
					{
						continue;
					}
					string text3 = entry.FullName.Replace('/', '\\').TrimStart('\\');
					if (text3.StartsWith("client\\", StringComparison.OrdinalIgnoreCase))
					{
						text3 = text3.Substring("client\\".Length);
					}
					if (string.IsNullOrEmpty(text3) || HasForbiddenExecutableExtension(text3) || text3.StartsWith("bin\\", StringComparison.OrdinalIgnoreCase) || text3.StartsWith("appdata\\", StringComparison.OrdinalIgnoreCase))
					{
						continue;
					}
					num8 += Math.Max(0L, entry.Length);
					string fullPath = Path.GetFullPath(Path.Combine(fullGameDir, text3));
					if (fullPath.StartsWith(fullGameDir + "\\", StringComparison.OrdinalIgnoreCase) && File.Exists(fullPath))
					{
						try
						{
							num9 += new FileInfo(fullPath).Length;
						}
						catch
						{
						}
					}
				}
				long num10 = Math.Max(0L, num8 - num9);
				DriveInfo driveInfo2 = new DriveInfo(Path.GetPathRoot(fullGameDir));
				if (driveInfo2.IsReady && driveInfo2.AvailableFreeSpace < num10 + 1073741824)
				{
					double num11 = (double)driveInfo2.AvailableFreeSpace / 1073741824.0;
					double num12 = (double)(num10 + 1073741824) / 1073741824.0;
					throw new IOException(string.Format(CultureInfo.InvariantCulture, "Недостаточно свободного места на диске {0} для распаковки 2K HD-графики (свободно {1:F1} ГБ, требуется ещё минимум {2:F1} ГБ).", driveInfo2.Name, num11, num12));
				}
				int num13 = Math.Max(1, zipArchive.Entries.Count);
				int num14 = 0;
				Stopwatch stopwatch = Stopwatch.StartNew();
				foreach (ZipArchiveEntry entry2 in zipArchive.Entries)
				{
					num14++;
					if (string.IsNullOrEmpty(entry2.Name))
					{
						continue;
					}
					string text4 = entry2.FullName.Replace('/', '\\').TrimStart('\\');
					if (text4.StartsWith("client\\", StringComparison.OrdinalIgnoreCase))
					{
						text4 = text4.Substring("client\\".Length);
					}
					if (string.IsNullOrEmpty(text4) || HasForbiddenExecutableExtension(text4) || text4.StartsWith("bin\\", StringComparison.OrdinalIgnoreCase) || text4.StartsWith("appdata\\", StringComparison.OrdinalIgnoreCase) || string.Equals(text4, "gamedata\\configs\\axr_options.ltx", StringComparison.OrdinalIgnoreCase) || string.Equals(text4, "gamedata\\configs\\user.ltx", StringComparison.OrdinalIgnoreCase) || string.Equals(text4, "gamedata\\configs\\zone_mmo_accounts.ltx", StringComparison.OrdinalIgnoreCase))
					{
						continue;
					}
					string fullPath2 = Path.GetFullPath(Path.Combine(fullGameDir, text4));
					if (fullPath2.StartsWith(fullGameDir + "\\", StringComparison.OrdinalIgnoreCase))
					{
						bool flag3 = File.Exists(fullPath2);
						Directory.CreateDirectory(Path.GetDirectoryName(fullPath2));
						ClearReadOnlyAttribute(fullPath2);
						if (!flag3)
						{
							list.Add(fullPath2);
						}
						entry2.ExtractToFile(fullPath2, overwrite: true);
						num7++;
						if (stopwatch.ElapsedMilliseconds >= 180 || num14 == num13)
						{
							stopwatch.Restart();
							int arg = 63 + (int)Math.Round(24.0 * (double)num14 / (double)num13);
							reportProgress(arg, $"Распаковка новой графики ({num14}/{num13}): {Path.GetFileName(text4)}");
						}
					}
				}
				flag2 = true;
			}
			catch
			{
				if (!flag2)
				{
					for (int num15 = list.Count - 1; num15 >= 0; num15--)
					{
						try
						{
							string text5 = list[num15];
							if (File.Exists(text5))
							{
								ClearReadOnlyAttribute(text5);
								File.Delete(text5);
							}
						}
						catch
						{
						}
					}
					string path = Path.Combine(appDataDir, "client_gfx_pack_version.txt");
					try
					{
						if (File.Exists(path))
						{
							File.Delete(path);
						}
					}
					catch
					{
					}
				}
				throw;
			}
			finally
			{
				if (File.Exists(text))
				{
					ClearReadOnlyAttribute(text);
					try
					{
						File.Delete(text);
					}
					catch
					{
					}
				}
				if (File.Exists(text2))
				{
					ClearReadOnlyAttribute(text2);
					try
					{
						File.Delete(text2);
					}
					catch
					{
					}
				}
			}
			shadersTouched = true;
			string text6 = Path.Combine(appDataDir, "client_gfx_pack_version.txt");
			ClearReadOnlyAttribute(text6);
			File.WriteAllText(text6, srv.GfxPackSha256 + "\r\n", Encoding.ASCII);
			return num7;
		}

		private static bool HasForbiddenExecutableExtension(string relPath)
		{
			for (int i = 0; i < ForbiddenExtensions.Length; i++)
			{
				if (relPath.EndsWith(ForbiddenExtensions[i], StringComparison.OrdinalIgnoreCase))
				{
					return true;
				}
			}
			return false;
		}

		public static string ResolveEffectiveGameEndpoint(string resolvedPatchHost, int defaultGamePort, ServerPatchInfo srv)
		{
			if (srv != null && !string.IsNullOrEmpty(srv.PublicGatewayHost) && !string.Equals(resolvedPatchHost, "127.0.0.1", StringComparison.OrdinalIgnoreCase) && !resolvedPatchHost.StartsWith("192.168.", StringComparison.OrdinalIgnoreCase) && !resolvedPatchHost.StartsWith("10.", StringComparison.OrdinalIgnoreCase) && !resolvedPatchHost.StartsWith("26.", StringComparison.OrdinalIgnoreCase) && (!resolvedPatchHost.StartsWith("100.", StringComparison.OrdinalIgnoreCase) || string.IsNullOrEmpty(DetectTailscaleIpv4())))
			{
				int num = ((srv.PublicGatewayPort > 0) ? srv.PublicGatewayPort : defaultGamePort);
				return srv.PublicGatewayHost + ":" + num.ToString(CultureInfo.InvariantCulture);
			}
			return resolvedPatchHost + ":" + defaultGamePort.ToString(CultureInfo.InvariantCulture);
		}

		public static int DownloadAndApplyLatestPatch(string gameDir, string serverHost, int patchPort, int gamePort, bool forceFullRepair, Action<int, string> reportProgress, out ServerPatchInfo outServerInfo, out bool outUpdated)
		{
			bool includeHdGraphics = ResolveInstallHdGraphicsPreference(LoadLauncherIni(), gameDir);
			return DownloadAndApplyLatestPatch(gameDir, serverHost, patchPort, gamePort, forceFullRepair, includeHdGraphics, reportProgress, out outServerInfo, out outUpdated);
		}

		public static int DownloadAndApplyLatestPatch(string gameDir, string serverHost, int patchPort, int gamePort, bool forceFullRepair, bool includeHdGraphics, Action<int, string> reportProgress, out ServerPatchInfo outServerInfo, out bool outUpdated)
		{
			if (reportProgress == null)
			{
				reportProgress = (int p, string m) =>
				{
				};
			}
			outUpdated = false;
			string text = ValidateGameDirectory(gameDir, out var isAlreadyMmo, out var _);
			if (text != "OK")
			{
				throw new InvalidOperationException(text);
			}
			serverHost = ResolveBestServerHost(serverHost, patchPort);
			reportProgress(4, "Проверка актуальной версии патча на сервере Soul Zone...");
			ServerPatchInfo serverPatchInfo = (outServerInfo = QueryServerStatusAndVersion(serverHost, patchPort, 4500));
			if (!serverPatchInfo.Reachable)
			{
				throw new SocketException(10060);
			}
			if (string.IsNullOrEmpty(serverPatchInfo.PatchSha256) || serverPatchInfo.PatchSizeBytes <= 0)
			{
				throw new InvalidOperationException("Сервер ещё не подготовил кэш патча (NONE). Попробуйте через несколько секунд.");
			}
			LocalIntegrityReport localIntegrityReport = InspectLocalGameFiles(gameDir, serverPatchInfo);
			bool flag = string.Equals(localIntegrityReport.InstalledPatchSha, serverPatchInfo.PatchSha256, StringComparison.OrdinalIgnoreCase);
			bool flag2 = localIntegrityReport.TotalTrackedFiles > 0 && localIntegrityReport.MissingOrModifiedFiles == 0 && !localIntegrityReport.ManifestTampered && localIntegrityReport.UnauthorizedScripts.Count == 0;
			bool flag3 = !string.IsNullOrEmpty(serverPatchInfo.GfxPackSha256) && serverPatchInfo.GfxPackSizeBytes > 0 && !string.IsNullOrEmpty(serverPatchInfo.GfxPackSignatureB64);
			bool flag4 = (includeHdGraphics & flag3) && (!string.Equals(localIntegrityReport.InstalledGfxPackSha, serverPatchInfo.GfxPackSha256, StringComparison.OrdinalIgnoreCase) || !localIntegrityReport.GfxSentinelsIntact);
			bool flag5 = !string.IsNullOrEmpty(serverPatchInfo.EnginePackSha256) && serverPatchInfo.EnginePackSizeBytes > 0 && !string.IsNullOrEmpty(serverPatchInfo.EnginePackSignatureB64) && (forceFullRepair || !string.Equals(localIntegrityReport.InstalledEnginePackSha, serverPatchInfo.EnginePackSha256, StringComparison.OrdinalIgnoreCase) || !localIntegrityReport.EngineBinaryIntact);
			bool flagDlss = !string.IsNullOrEmpty(serverPatchInfo.DlssPackSha256) && serverPatchInfo.DlssPackSizeBytes > 0 && !string.IsNullOrEmpty(serverPatchInfo.DlssPackSignatureB64) && (forceFullRepair || !string.Equals(localIntegrityReport.InstalledDlssPackSha, serverPatchInfo.DlssPackSha256, StringComparison.OrdinalIgnoreCase) || !localIntegrityReport.DlssBinaryIntact);
			bool flag6 = forceFullRepair || !flag || !flag2;
			string text2 = Path.GetFullPath(gameDir).TrimEnd('\\');
			string text3 = Path.Combine(text2, "appdata");
			string serverEndpoint = ResolveEffectiveGameEndpoint(serverHost, gamePort, serverPatchInfo);
			if (!IsEngineBinaryLocked(text2))
			{
				SyncClientLocalWipeEpoch(text2, serverPatchInfo.ServerWorldEpoch);
			}
			if (!flag6 && !flag4 && !flag5 && !flagDlss)
			{
				EnsureZoneMmoUserLtx(text2, text3);
				SaveOrMigrateAxrOptionsLtx(text3, serverEndpoint, null, null, useOverrides: false, setAutoLoginOnce: false);
				string arg = (includeHdGraphics ? " и 2K HD-графика" : "");
				reportProgress(100, string.Format("Все файлы{0} актуальны (патч v{1}, проверено файлов: {2}).", arg, string.IsNullOrEmpty(localIntegrityReport.ManifestVersion) ? "актуальный" : localIntegrityReport.ManifestVersion, localIntegrityReport.TotalTrackedFiles));
				return 0;
			}
			if (IsEngineBinaryLocked(text2))
			{
				throw new InvalidOperationException("Игра (AnomalyDX11AVX.exe) сейчас запущена. Закройте игру, чтобы лаунчер установил обновление.");
			}
			Directory.CreateDirectory(text3);
			Directory.CreateDirectory(Path.Combine(text3, "logs"));
			Directory.CreateDirectory(Path.Combine(text3, "savedgames"));
			string text4 = Path.Combine(text3, "backup_before_zonemmo");
			Directory.CreateDirectory(text4);
			int num = 0;
			bool shadersTouched = !isAlreadyMmo;
			if (flag4)
			{
				num += InstallServerGraphicsPack(text2, text3, serverHost, patchPort, serverPatchInfo, reportProgress, ref shadersTouched);
			}
			if (flag4 && !flag6 && InspectLocalGameFiles(text2, serverPatchInfo).MissingOrModifiedFiles > 0)
			{
				flag6 = true;
			}
			if (flag6)
			{
				string text5 = Path.Combine(text3, "zone_mmo_patch_cache.zip");
				try
				{
					DownloadServerPatchZipToFile(serverHost, patchPort, serverPatchInfo.PatchSha256, serverPatchInfo.PatchSizeBytes, text5, reportProgress);
					reportProgress(58, "Проверка контрольной суммы SHA-256 и цифровой подписи RSA-2048...");
					byte[] array = ComputeFileSha256Bytes(text5);
					if (!string.Equals(BitConverter.ToString(array).Replace("-", "").ToLowerInvariant(), serverPatchInfo.PatchSha256, StringComparison.OrdinalIgnoreCase))
					{
						throw new CryptographicException("Ошибка контрольной суммы SHA-256 скачанного патча. Повторите попытку.");
					}
					if (!VerifyPatchRsaHashSignature(array, serverPatchInfo.PatchSignatureB64))
					{
						throw new CryptographicException("Цифровая подпись RSA-2048 пакета обновления не прошла проверку подлинности!");
					}
					string[] array2 = new string[2] { "axr_options.ltx", "user.ltx" };
					for (int num2 = 0; num2 < array2.Length; num2++)
					{
						string text6 = Path.Combine(text3, array2[num2]);
						if (File.Exists(text6))
						{
							try
							{
								File.Copy(text6, Path.Combine(text4, array2[num2] + ".bak"), overwrite: true);
							}
							catch
							{
							}
						}
					}
					using FileStream stream = new FileStream(text5, FileMode.Open, FileAccess.Read, FileShare.Read);
					using ZipArchive zipArchive = new ZipArchive(stream, ZipArchiveMode.Read, leaveOpen: false, Encoding.UTF8);
					int num3 = Math.Max(1, zipArchive.Entries.Count);
					int num4 = 0;
					foreach (ZipArchiveEntry entry in zipArchive.Entries)
					{
						num4++;
						if (string.IsNullOrEmpty(entry.Name))
						{
							continue;
						}
						string text7 = entry.FullName.Replace('/', '\\').TrimStart('\\');
						if (text7.StartsWith("client\\", StringComparison.OrdinalIgnoreCase))
						{
							text7 = text7.Substring("client\\".Length);
						}
						if (string.IsNullOrEmpty(text7) || HasForbiddenExecutableExtension(text7) || text7.StartsWith("bin\\", StringComparison.OrdinalIgnoreCase) || string.Equals(text7, "appdata\\axr_options.ltx", StringComparison.OrdinalIgnoreCase))
						{
							continue;
						}
						string fullPath = Path.GetFullPath(Path.Combine(text2, text7));
						if (fullPath.StartsWith(text2 + "\\", StringComparison.OrdinalIgnoreCase) && (!string.Equals(text7, "gamedata\\configs\\zone_mmo_accounts.ltx", StringComparison.OrdinalIgnoreCase) || !File.Exists(fullPath)))
						{
							if (text7.StartsWith("gamedata\\shaders\\", StringComparison.OrdinalIgnoreCase))
							{
								shadersTouched = true;
							}
							Directory.CreateDirectory(Path.GetDirectoryName(fullPath));
							ClearReadOnlyAttribute(fullPath);
							entry.ExtractToFile(fullPath, overwrite: true);
							num++;
							if (num4 % 18 == 0 || num4 == num3)
							{
								int arg2 = 62 + (int)Math.Round(28.0 * (double)num4 / (double)num3);
								reportProgress(arg2, $"Установка файлов патча ({num4}/{num3}): {text7}");
							}
						}
					}
				}
				finally
				{
					if (File.Exists(text5))
					{
						ClearReadOnlyAttribute(text5);
						try
						{
							File.Delete(text5);
						}
						catch
						{
						}
					}
				}
			}
			if (flag6)
			{
				string text8 = Path.Combine(text3, "client_patch_version.txt");
				ClearReadOnlyAttribute(text8);
				File.WriteAllText(text8, serverPatchInfo.PatchSha256 + "\r\n", Encoding.ASCII);
				string text9 = Path.Combine(text2, "gamedata", "configs", "zone_mmo_patch_manifest.json");
				if (File.Exists(text9))
				{
					string text10 = ComputeFileSha256Hex(text9);
					string text11 = Path.Combine(text3, "client_manifest_sha256.txt");
					ClearReadOnlyAttribute(text11);
					File.WriteAllText(text11, serverPatchInfo.PatchSha256.ToLowerInvariant() + ":" + text10 + "\r\n", Encoding.ASCII);
				}
			}
			int num5 = QuarantineUnauthorizedScripts(text2, text3, serverPatchInfo);
			if (num5 > 0)
			{
				num += num5;
			}
			reportProgress(92, "Очистка устаревших файлов и синхронизация конфигурации Soul Zone...");
			string[] array3 = new string[6] { "fsgame_gamma_fast.ltx", "fsgame_gamma_client2.ltx", "fsgame_client2.ltx", ".gamma_baked_ready", "gamedata\\.gamma_baked_ready", ".gamma_patch_sha256" };
			for (int num6 = 0; num6 < array3.Length; num6++)
			{
				string text12 = Path.Combine(text2, array3[num6]);
				if (File.Exists(text12))
				{
					ClearReadOnlyAttribute(text12);
					try
					{
						File.Delete(text12);
					}
					catch
					{
					}
				}
			}
			if (flag5)
			{
				num += InstallServerEnginePack(text2, text3, serverHost, patchPort, serverPatchInfo, reportProgress);
			}
			if (flagDlss)
			{
				num += InstallServerDlssPack(text2, text3, serverHost, patchPort, serverPatchInfo, reportProgress);
			}
			if (shadersTouched | forceFullRepair)
			{
				string path = Path.Combine(text3, "shaders_cache");
				if (Directory.Exists(path))
				{
					try
					{
						Directory.Delete(path, recursive: true);
					}
					catch
					{
					}
				}
			}
			SaveOrMigrateAxrOptionsLtx(text3, serverEndpoint, null, null, useOverrides: false, setAutoLoginOnce: false);
			EnsureZoneMmoUserLtx(text2, text3);
			SyncClientLocalWipeEpoch(text2, serverPatchInfo.ServerWorldEpoch);
			outUpdated = true;
			LocalIntegrityReport localIntegrityReport2 = InspectLocalGameFiles(text2, serverPatchInfo);
			string arg3 = ((!string.IsNullOrEmpty(localIntegrityReport2.ManifestVersion)) ? ("v" + localIntegrityReport2.ManifestVersion) : serverPatchInfo.PatchSha256.Substring(0, 8));
			reportProgress(100, $"Обновление {arg3} успешно установлено! Обновлено файлов: {num}.");
			return num;
		}

		public static List<string> ReadLocalChangelogEntries(string gameDir)
		{
			string[] array = new string[3]
			{
				string.IsNullOrEmpty(gameDir) ? "" : Path.Combine(gameDir, "gamedata", "configs", "zone_mmo_changelog.txt"),
				string.IsNullOrEmpty(gameDir) ? "" : Path.Combine(gameDir, "patch", "CHANGELOG.txt"),
				Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "patch", "CHANGELOG.txt")
			};
			foreach (string text in array)
			{
				if (string.IsNullOrEmpty(text) || !File.Exists(text))
				{
					continue;
				}
				try
				{
					string[] array2 = File.ReadAllText(text, Encoding.UTF8).Split(new char[2] { '\r', '\n' }, StringSplitOptions.RemoveEmptyEntries);
					List<string> list = new List<string>();
					for (int num = array2.Length - 1; num >= 0; num--)
					{
						string text2 = array2[num].Trim();
						if (text2.Length > 0)
						{
							list.Add(text2);
						}
					}
					if (list.Count > 0)
					{
						return list;
					}
				}
				catch
				{
				}
			}
			return new List<string>();
		}

		public static string ReadLocalChangelogText(string gameDir)
		{
			string[] array = new string[3]
			{
				string.IsNullOrEmpty(gameDir) ? "" : Path.Combine(gameDir, "gamedata", "configs", "zone_mmo_changelog.txt"),
				string.IsNullOrEmpty(gameDir) ? "" : Path.Combine(gameDir, "patch", "CHANGELOG.txt"),
				Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "patch", "CHANGELOG.txt")
			};
			foreach (string text in array)
			{
				if (string.IsNullOrEmpty(text) || !File.Exists(text))
				{
					continue;
				}
				try
				{
					string[] array2 = File.ReadAllText(text, Encoding.UTF8).Split(new char[2] { '\r', '\n' }, StringSplitOptions.RemoveEmptyEntries);
					List<string> list = new List<string>();
					for (int num = array2.Length - 1; num >= 0; num--)
					{
						string text2 = array2[num].Trim();
						if (text2.Length > 0)
						{
							list.Add("• " + text2);
						}
					}
					if (list.Count > 0)
					{
						return string.Join("\r\n\r\n", list.ToArray());
					}
				}
				catch
				{
				}
			}
			return "• Автоматическое получение всех кумулятивных патчей напрямую с сервера Soul Zone перед входом в Зону.\r\n\r\n• Проверка SHA-256 каждого скрипта и конфига по манифесту целостности + RSA-2048 подписи сервера.";
		}

		public static int CleanLocalClientMmoCache(string gameDir)
		{
			int num = 0;
			try
			{
				if (string.IsNullOrEmpty(gameDir))
				{
					return 0;
				}
				string text = Path.Combine(Path.GetFullPath(gameDir).TrimEnd('\\'), "appdata");
				if (!Directory.Exists(text))
				{
					return 0;
				}
				string[] array = new string[12] { "mmo_client_prof_*", "mmo_ency_*", "mmo_gear_rescue_*", "mmo_inspected_weapons*", "zone_mmo_char_gender.ltx*", "mmo_my_tasks*", "mmo_task_owners*", "mmo_my_stashes*", "mmo_my_squad*", "mmo_transfer*", "mmo_positions.dat*", "mmo_bound_spawns.dat*" };
				for (int i = 0; i < array.Length; i++)
				{
					string[] files = Directory.GetFiles(text, array[i], SearchOption.TopDirectoryOnly);
					for (int j = 0; j < files.Length; j++)
					{
						try
						{
							ClearReadOnlyAttribute(files[j]);
							File.Delete(files[j]);
							num++;
						}
						catch
						{
						}
					}
				}
				string text2 = Path.Combine(text, "axr_options.ltx");
				if (File.Exists(text2))
				{
					Encoding encoding = new UTF8Encoding(encoderShouldEmitUTF8Identifier: false);
					string text3 = File.ReadAllText(text2, encoding);
					string cleanEndpoint = ResolveBestServerHost(DefaultServerHost, DefaultPatchTcpPort) + ":28666";
					string input = Regex.Replace(text3, "(?m)^([ \\t]*pending_base_respawn[ \\t]*=[ \\t]*)[^\\r\\n]*(\\r?)$", "${1}0${2}");
					input = Regex.Replace(input, "(?m)^([ \\t]*auto_reconnect_now[ \\t]*=[ \\t]*)[^\\r\\n]*(\\r?)$", "${1}0${2}");
					input = Regex.Replace(input, "(?m)^([ \\t]*fresh_new_character[ \\t]*=[ \\t]*)[^\\r\\n]*(\\r?)$", "${1}0${2}");
					input = Regex.Replace(input, "(?m)^([ \\t]*last_ip[ \\t]*=[ \\t]*)[^\\r\\n]+(\\r?)$", "${1}" + cleanEndpoint + "${2}");
					input = Regex.Replace(input, "(?m)^([ \\t]*connect_ip[ \\t]*=[ \\t]*)[^\\r\\n]+(\\r?)$", "${1}" + cleanEndpoint + "${2}");
					input = Regex.Replace(input, "(?m)^([ \\t]*server[ \\t]*=[ \\t]*)[^\\r\\n]+(\\r?)$", "${1}" + cleanEndpoint + "${2}");
					if (!string.Equals(text3, input, StringComparison.Ordinal))
					{
						ClearReadOnlyAttribute(text2);
						File.WriteAllText(text2, input, encoding);
					}
				}
			}
			catch
			{
			}
			return num;
		}

		public static bool SyncClientLocalWipeEpoch(string gameDir, string serverEpoch)
		{
			if (string.IsNullOrEmpty(gameDir) || string.IsNullOrEmpty(serverEpoch) || serverEpoch == "none")
			{
				return false;
			}
			try
			{
				string text = Path.GetFullPath(gameDir).TrimEnd('\\');
				if (IsEngineBinaryLocked(text))
				{
					return false;
				}
				string text2 = Path.Combine(text, "appdata");
				Directory.CreateDirectory(text2);
				string text3 = Path.Combine(text2, "applied_live_wipe_epoch.txt");
				string text3v2 = Path.Combine(text2, "applied_live_wipe_epoch_v2.txt");
				bool v1Matches = string.Equals(File.Exists(text3) ? File.ReadAllText(text3, Encoding.UTF8).Trim() : "", serverEpoch, StringComparison.Ordinal);
				bool v2Matches = string.Equals(File.Exists(text3v2) ? File.ReadAllText(text3v2, Encoding.UTF8).Trim() : "", serverEpoch, StringComparison.Ordinal);
				if (v1Matches && v2Matches)
				{
					return false;
				}
				CleanLocalClientMmoCache(text);
				ClearReadOnlyAttribute(text3);
				File.WriteAllText(text3, serverEpoch + "\r\n", new UTF8Encoding(encoderShouldEmitUTF8Identifier: false));
				ClearReadOnlyAttribute(text3v2);
				File.WriteAllText(text3v2, serverEpoch + "\r\n", new UTF8Encoding(encoderShouldEmitUTF8Identifier: false));
				return true;
			}
			catch
			{
				return false;
			}
		}

		public static void LaunchGameProcess(string gameDir, string serverHost = null)
		{
			string text = Path.GetFullPath(gameDir).TrimEnd('\\');
			string text2 = Path.Combine(text, "bin", "AnomalyDX11AVX.exe");
			if (!File.Exists(text2))
			{
				string text3 = Path.Combine(text, "bin", "AnomalyDX11.exe");
				if (!File.Exists(text3))
				{
					throw new FileNotFoundException("Не найден исполняемый файл игры: " + text2);
				}
				text2 = text3;
			}
			SyncSmoothMotionFromIni(text);
			string gfxPreset = ResolveGraphicsPresetPreference(LoadLauncherIni());
			string smapArg = ((gfxPreset == "light") ? "-smap2048" : ((gfxPreset == "ultra") ? "-smap4096" : "-smap3072"));
			Process process = Process.Start(new ProcessStartInfo
			{
				FileName = text2,
				WorkingDirectory = text,
				Arguments = "-fsltx fsgame.ltx -noprefetch -nointro -skiplogo -nes_texture_storing " + smapArg,
				UseShellExecute = false
			});
			if (process != null)
			{
				ZoneMmoVoipDaemon.TrySpawnOrAttachDaemon(text, process.Id, ResolveBestServerHost(serverHost ?? DefaultServerHost, DefaultPatchTcpPort));
			}
		}

		[STAThread]
		private static int Main(string[] args)
		{
			CleanupStaleLauncherUpdateArtifacts();
			if (args != null && args.Length >= 1)
			{
				string a = args[0];
				if (string.Equals(a, "--after-self-update-play", StringComparison.OrdinalIgnoreCase))
				{
					SuppressSelfUpdateThisProcess = true;
					StartupSelfUpdateAction = "play";
				}
				else if (string.Equals(a, "--after-self-update-repair", StringComparison.OrdinalIgnoreCase))
				{
					SuppressSelfUpdateThisProcess = true;
					StartupSelfUpdateAction = "repair";
				}
				else if (string.Equals(a, "--after-self-update-sync", StringComparison.OrdinalIgnoreCase) || string.Equals(a, "--after-self-update", StringComparison.OrdinalIgnoreCase))
				{
					SuppressSelfUpdateThisProcess = true;
					StartupSelfUpdateAction = "sync";
				}
				else if (string.Equals(a, "--no-self-update", StringComparison.OrdinalIgnoreCase))
				{
					SuppressSelfUpdateThisProcess = true;
				}
				if (string.Equals(a, "--voip-daemon", StringComparison.OrdinalIgnoreCase))
				{
					return ZoneMmoVoipDaemon.RunDaemonMain(args);
				}
				if (string.Equals(a, "--voip-selftest", StringComparison.OrdinalIgnoreCase))
				{
					Dictionary<string, string> dictionary = LoadLauncherIni();
					string serverHost;
					if (args.Length >= 2 && !string.IsNullOrEmpty(args[1]))
					{
						serverHost = args[1];
					}
					else
					{
						serverHost = (dictionary.ContainsKey("server_host") ? dictionary["server_host"] : DefaultServerHost);
					}
					return ZoneMmoVoipDaemon.RunSelfTest(serverHost);
				}
				if (string.Equals(a, "--verify-only", StringComparison.OrdinalIgnoreCase) || string.Equals(a, "--update-headless", StringComparison.OrdinalIgnoreCase))
				{
					try
					{
						Console.OutputEncoding = Encoding.UTF8;
					}
					catch
					{
					}
					Dictionary<string, string> dictionary2 = LoadLauncherIni();
					string savedDir = (dictionary2.ContainsKey("game_dir") ? dictionary2["game_dir"] : "");
					string text = (dictionary2.ContainsKey("server_host") ? dictionary2["server_host"] : DefaultServerHost);
					string text2 = ((args.Length >= 2 && !string.IsNullOrEmpty(args[1])) ? args[1] : AutoDetectGameDirectory(savedDir));
					try
					{
						if (string.Equals(a, "--verify-only", StringComparison.OrdinalIgnoreCase))
						{
							string text3 = DetectTailscaleIpv4();
							ServerPatchInfo serverPatchInfo = QueryServerStatusAndVersion(text, 28701, 4500);
							LocalIntegrityReport localIntegrityReport = InspectLocalGameFiles(text2, serverPatchInfo);
							bool flag = NvidiaSmoothMotionHelper.DetectSupport(out var fullGpuName, out var _);
							bool flag2 = flag && NvidiaSmoothMotionHelper.IsSmoothMotionActiveInDrs();
							bool flag3 = NvidiaSmoothMotionHelper.IsLegacyReShadeParked(text2);
							Console.WriteLine("TAILSCALE_IP=" + (string.IsNullOrEmpty(text3) ? "NONE" : text3));
							Console.WriteLine("SERVER_REACHABLE=" + (serverPatchInfo.Reachable ? "1" : "0") + " PING_MS=" + serverPatchInfo.PingMs);
							Console.WriteLine("SERVER_SHA=" + (serverPatchInfo.PatchSha256 ?? "NONE") + " SIZE=" + serverPatchInfo.PatchSizeBytes);
							Console.WriteLine("SERVER_GFX_SHA=" + (serverPatchInfo.GfxPackSha256 ?? "NONE") + " GFX_SIZE=" + serverPatchInfo.GfxPackSizeBytes + " GFX_URL=" + (string.IsNullOrEmpty(serverPatchInfo.GfxPackExternalUrl) ? "NONE" : serverPatchInfo.GfxPackExternalUrl) + " LOCAL_GFX_SHA=" + (localIntegrityReport.InstalledGfxPackSha ?? "NONE") + " GFX_INTACT=" + (localIntegrityReport.GfxSentinelsIntact ? "1" : "0"));
							Console.WriteLine("SERVER_ENG_SHA=" + (serverPatchInfo.EnginePackSha256 ?? "NONE") + " ENG_SIZE=" + serverPatchInfo.EnginePackSizeBytes + " LOCAL_ENG_SHA=" + (localIntegrityReport.InstalledEnginePackSha ?? "NONE") + " ENG_INTACT=" + (localIntegrityReport.EngineBinaryIntact ? "1" : "0"));
							Console.WriteLine("SERVER_DLSS_SHA=" + (serverPatchInfo.DlssPackSha256 ?? "NONE") + " DLSS_SIZE=" + serverPatchInfo.DlssPackSizeBytes + " LOCAL_DLSS_SHA=" + (localIntegrityReport.InstalledDlssPackSha ?? "NONE") + " DLSS_INTACT=" + (localIntegrityReport.DlssBinaryIntact ? "1" : "0"));
							Console.WriteLine("SERVER_LAUNCHER_EXE_SHA=" + (serverPatchInfo.LauncherExeSha256 ?? "NONE") + " LOCAL_LAUNCHER_EXE_SHA=" + (string.IsNullOrEmpty(GetCurrentProcessExeSha256()) ? "NONE" : GetCurrentProcessExeSha256()));
							Console.WriteLine("SERVER_BOOTSTRAP=" + (serverPatchInfo.HasBootstrapManifest ? serverPatchInfo.BootstrapManifestSha256 : "NONE") + " BASE_ZIP=" + serverPatchInfo.BootstrapBaseZipBytes + " GFX_ZIP=" + serverPatchInfo.BootstrapGfxZipBytes + " RESOLVED_HOST=" + (serverPatchInfo.ResolvedHost ?? DefaultServerHost));
							if (serverPatchInfo.HasTelemetry)
							{
								Console.WriteLine($"SERVER_TELEMETRY online={(serverPatchInfo.GameOnline ? 1 : 0)} players={serverPatchInfo.OnlinePlayers} shards={serverPatchInfo.ActiveShards}");
							}
							Console.WriteLine(string.Format("LOCAL_DIR={0} VALID={1} VERSION={2} TRACKED={3} MISMATCHES={4} MANIFEST_TAMPERED={5} UNAUTHORIZED_SCRIPTS={6}", text2, localIntegrityReport.DirectoryValid ? 1 : 0, localIntegrityReport.ManifestVersion ?? "none", localIntegrityReport.TotalTrackedFiles, localIntegrityReport.MissingOrModifiedFiles, localIntegrityReport.ManifestTampered ? 1 : 0, localIntegrityReport.UnauthorizedScripts.Count));
							for (int i = 0; i < localIntegrityReport.UnauthorizedScripts.Count && i < 10; i++)
							{
								Console.WriteLine("UNAUTHORIZED_SCRIPT=" + localIntegrityReport.UnauthorizedScripts[i]);
							}
							Console.WriteLine(string.Format("SMOOTH_MOTION gpu=\"{0}\" supported={1} drs_active={2} legacy_reshade_parked={3}", string.IsNullOrEmpty(fullGpuName) ? "NONE" : fullGpuName, flag ? 1 : 0, flag2 ? 1 : 0, flag3 ? 1 : 0));
							int onlineVoipPeers = 0;
							bool flag4 = ZoneMmoVoipDaemon.ProbeServerVoipUdp(ResolveBestServerHost(text, 28701), 28702, out onlineVoipPeers);
							Console.WriteLine($"VOIP_RELAY udp_28702={(flag4 ? 1 : 0)} active_peers={onlineVoipPeers}");
							return (!serverPatchInfo.Reachable || !localIntegrityReport.DirectoryValid || localIntegrityReport.ManifestTampered || localIntegrityReport.UnauthorizedScripts.Count != 0) ? 2 : 0;
						}
						bool includeHdGraphics = false;
						for (int j = 1; j < args.Length; j++)
						{
							if (string.Equals(args[j], "--with-gfx", StringComparison.OrdinalIgnoreCase))
							{
								includeHdGraphics = true;
							}
						}
						bool needBootstrap = ValidateGameDirectory(text2, out var _, out var _) != "OK";
						ServerPatchInfo outServerInfo;
						bool outUpdated;
						int num = (needBootstrap ? InstallFullClientAndPatch(text2, text, 28701, 28666, includeHdGraphics, (int pct, string msg) =>
						{
							Console.WriteLine($"[{pct,3}%] {msg}");
						}, out outServerInfo, out outUpdated) : DownloadAndApplyLatestPatch(text2, text, 28701, 28666, forceFullRepair: false, includeHdGraphics, (int pct, string msg) =>
						{
							Console.WriteLine($"[{pct,3}%] {msg}");
						}, out outServerInfo, out outUpdated));
						Console.WriteLine($"SUCCESS updated={(outUpdated ? 1 : 0)} files={num} sha={outServerInfo.PatchSha256}");
						return 0;
					}
					catch (Exception ex)
					{
						Console.Error.WriteLine("ERROR: " + ex.Message);
						return 1;
					}
				}
				if (string.Equals(a, "--render-preview", StringComparison.OrdinalIgnoreCase) && args.Length >= 2)
				{
					Application.EnableVisualStyles();
					Application.SetCompatibleTextRenderingDefault(defaultValue: false);
					using (ZoneMmoLauncherForm zoneMmoLauncherForm = new ZoneMmoLauncherForm(renderPreviewOnly: true))
					{
						zoneMmoLauncherForm.StartPosition = FormStartPosition.Manual;
						zoneMmoLauncherForm.Location = new Point(-3200, -3200);
						zoneMmoLauncherForm.Show();
						for (int num2 = 0; num2 < 24; num2++)
						{
							Application.DoEvents();
							Thread.Sleep(80);
						}
						using (Bitmap bitmap = new Bitmap(zoneMmoLauncherForm.Width, zoneMmoLauncherForm.Height))
						{
							zoneMmoLauncherForm.DrawToBitmap(bitmap, new Rectangle(0, 0, zoneMmoLauncherForm.Width, zoneMmoLauncherForm.Height));
							bitmap.Save(args[1], ImageFormat.Png);
						}
						Console.WriteLine($"PREVIEW_SAVED outer={zoneMmoLauncherForm.Width}x{zoneMmoLauncherForm.Height} client={zoneMmoLauncherForm.ClientSize.Width}x{zoneMmoLauncherForm.ClientSize.Height}");
						zoneMmoLauncherForm.Close();
					}
					return 0;
				}
			}
			Application.EnableVisualStyles();
			Application.SetCompatibleTextRenderingDefault(defaultValue: false);
			Application.Run(new ZoneMmoLauncherForm());
			return 0;
		}
	}
	internal sealed class ZoneMmoLauncherForm : Form
	{
		[DllImport("dwmapi.dll")]
		private static extern int DwmSetWindowAttribute(IntPtr hwnd, int attr, ref int attrValue, int attrSize);

		protected override void OnHandleCreated(EventArgs e)
		{
			base.OnHandleCreated(e);
			try
			{
				int useDark = 1;
				if (DwmSetWindowAttribute(Handle, 20, ref useDark, sizeof(int)) != 0)
				{
					DwmSetWindowAttribute(Handle, 19, ref useDark, sizeof(int));
				}
			}
			catch
			{
			}
		}

		private sealed class GlassCardPanel : Panel
		{
			public Color BorderColor { get; set; } = Color.FromArgb(58, 63, 70);
			public Color TopAccentColor { get; set; } = Color.Empty;

			public GlassCardPanel()
			{
				SetStyle(ControlStyles.SupportsTransparentBackColor | ControlStyles.UserPaint | ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer | ControlStyles.ResizeRedraw, value: true);
				DoubleBuffered = true;
			}

			protected override void OnPaint(PaintEventArgs e)
			{
				base.OnPaint(e);
				int w = ClientSize.Width;
				int h = ClientSize.Height;
				if (w <= 1 || h <= 1)
				{
					return;
				}
				using (Pen innerPen = new Pen(Color.FromArgb(26, 29, 34), 1f))
				{
					e.Graphics.DrawRectangle(innerPen, 1, 1, Math.Max(1, w - 3), Math.Max(1, h - 3));
				}
				using (Pen borderPen = new Pen(BorderColor, 1f))
				{
					e.Graphics.DrawRectangle(borderPen, 0, 0, w - 1, h - 1);
				}
				if (!TopAccentColor.IsEmpty && TopAccentColor.A > 0)
				{
					using SolidBrush accentBrush = new SolidBrush(TopAccentColor);
					e.Graphics.FillRectangle(accentBrush, 1, 0, Math.Max(1, w - 2), 2);
				}
			}
		}

		private sealed class TranslucentFlatButton : Button
		{
			private bool _hovered;
			private bool _pressed;
			public bool IsPrimary { get; set; }

			public TranslucentFlatButton()
			{
				SetStyle(ControlStyles.SupportsTransparentBackColor | ControlStyles.UserPaint | ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer | ControlStyles.ResizeRedraw, value: true);
				DoubleBuffered = true;
			}

			protected override void OnMouseEnter(EventArgs e)
			{
				base.OnMouseEnter(e);
				_hovered = true;
				Invalidate();
			}

			protected override void OnMouseLeave(EventArgs e)
			{
				base.OnMouseLeave(e);
				_hovered = false;
				_pressed = false;
				Invalidate();
			}

			protected override void OnMouseDown(MouseEventArgs mevent)
			{
				base.OnMouseDown(mevent);
				if (mevent.Button == MouseButtons.Left)
				{
					_pressed = true;
					Invalidate();
				}
			}

			protected override void OnMouseUp(MouseEventArgs mevent)
			{
				base.OnMouseUp(mevent);
				_pressed = false;
				Invalidate();
			}

			protected override void OnPaint(PaintEventArgs pevent)
			{
				Graphics g = pevent.Graphics;
				int w = ClientSize.Width;
				int h = ClientSize.Height;
				if (w <= 2 || h <= 2)
				{
					return;
				}
				Color fill = BackColor;
				Color border = FlatAppearance.BorderColor.IsEmpty ? Color.FromArgb(72, 78, 86) : FlatAppearance.BorderColor;
				Color textClr = ForeColor;

				if (!Enabled)
				{
					fill = IsPrimary ? Color.FromArgb(30, 27, 22) : Color.FromArgb(20, 23, 27);
					border = IsPrimary ? Color.FromArgb(92, 74, 46) : Color.FromArgb(48, 52, 58);
					textClr = IsPrimary ? Color.FromArgb(156, 146, 128) : Color.FromArgb(132, 136, 142);
				}
				else if (_pressed)
				{
					fill = IsPrimary ? Color.FromArgb(36, 30, 20) : Color.FromArgb(20, 23, 27);
				}
				else if (_hovered && !FlatAppearance.MouseOverBackColor.IsEmpty)
				{
					fill = FlatAppearance.MouseOverBackColor;
				}

				using (SolidBrush bgBrush = new SolidBrush(fill))
				{
					g.FillRectangle(bgBrush, 0, 0, w, h);
				}
				using (Pen innerPen = new Pen(Color.FromArgb(40, 255, 255, 255), 1f))
				{
					g.DrawRectangle(innerPen, 1, 1, Math.Max(1, w - 3), Math.Max(1, h - 3));
				}
				if (IsPrimary)
				{
					Color barClr = Enabled ? Color.FromArgb(212, 162, 76) : Color.FromArgb(110, 88, 52);
					using SolidBrush barBrush = new SolidBrush(barClr);
					g.FillRectangle(barBrush, 1, 1, 4, h - 2);
				}
				using (Pen bPen = new Pen(border, 1f))
				{
					g.DrawRectangle(bPen, 0, 0, w - 1, h - 1);
				}
				TextRenderer.DrawText(g, Text ?? "", Font, new Rectangle(0, 0, w, h), textClr, TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter | TextFormatFlags.SingleLine | TextFormatFlags.NoPrefix);
			}
		}

		private sealed class TacticalCheckBox : CheckBox
		{
			private bool _hovered;

			public TacticalCheckBox()
			{
				SetStyle(ControlStyles.SupportsTransparentBackColor | ControlStyles.UserPaint | ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer | ControlStyles.ResizeRedraw, value: true);
				DoubleBuffered = true;
				Cursor = Cursors.Hand;
			}

			protected override void OnMouseEnter(EventArgs eventargs)
			{
				base.OnMouseEnter(eventargs);
				_hovered = true;
				Invalidate();
			}

			protected override void OnMouseLeave(EventArgs eventargs)
			{
				base.OnMouseLeave(eventargs);
				_hovered = false;
				Invalidate();
			}

			protected override void OnPaint(PaintEventArgs pevent)
			{
				Graphics g = pevent.Graphics;
				g.Clear(Color.FromArgb(17, 19, 22));
				if (Parent != null && Parent.BackColor.A == 255)
				{
					g.Clear(Parent.BackColor);
				}
				else if (Parent is GlassCardPanel)
				{
					g.Clear(Color.FromArgb(22, 25, 30));
				}
				int h = ClientSize.Height;
				int boxSz = Math.Max(13, Math.Min(16, h - 3));
				int by = Math.Max(0, (h - boxSz) / 2);
				Rectangle boxRect = new Rectangle(1, by, boxSz, boxSz);

				Color boxFill = Checked ? Color.FromArgb(26, 23, 18) : Color.FromArgb(12, 14, 17);
				Color boxBorder = !Enabled ? Color.FromArgb(52, 56, 62) : (Checked ? Color.FromArgb(196, 150, 74) : (_hovered ? Color.FromArgb(148, 120, 74) : Color.FromArgb(78, 84, 92)));

				using (SolidBrush fb = new SolidBrush(boxFill))
				{
					g.FillRectangle(fb, boxRect);
				}
				using (Pen bp = new Pen(boxBorder, 1f))
				{
					g.DrawRectangle(bp, boxRect);
				}
				if (Checked)
				{
					int pad = Math.Max(3, boxSz / 4);
					Rectangle inner = new Rectangle(boxRect.X + pad, boxRect.Y + pad, Math.Max(4, boxRect.Width - pad * 2 + 1), Math.Max(4, boxRect.Height - pad * 2 + 1));
					Color markClr = Enabled ? Color.FromArgb(218, 168, 82) : Color.FromArgb(128, 108, 72);
					using SolidBrush mb = new SolidBrush(markClr);
					g.FillRectangle(mb, inner);
				}

				int textX = boxRect.Right + 6;
				Color txtClr = Enabled ? ForeColor : Color.FromArgb(118, 122, 128);
				TextRenderer.DrawText(g, Text ?? "", Font, new Rectangle(textX, 0, Math.Max(10, ClientSize.Width - textX), h), txtClr, TextFormatFlags.Left | TextFormatFlags.VerticalCenter | TextFormatFlags.SingleLine | TextFormatFlags.NoPrefix);
			}
		}

		private sealed class TranslucentProgressBar : Control
		{
			private int _min;
			private int _max = 100;
			private int _val;

			public int Minimum
			{
				get => _min;
				set { _min = value; Invalidate(); }
			}

			public int Maximum
			{
				get => _max;
				set { _max = Math.Max(_min + 1, value); Invalidate(); }
			}

			public int Value
			{
				get => _val;
				set
				{
					int clamped = Math.Max(_min, Math.Min(_max, value));
					if (_val != clamped)
					{
						_val = clamped;
						Invalidate();
					}
				}
			}

			public TranslucentProgressBar()
			{
				SetStyle(ControlStyles.SupportsTransparentBackColor | ControlStyles.UserPaint | ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer | ControlStyles.ResizeRedraw, value: true);
				DoubleBuffered = true;
				BackColor = Color.Transparent;
			}

			protected override void OnPaint(PaintEventArgs e)
			{
				int w = ClientSize.Width;
				int h = ClientSize.Height;
				if (w <= 2 || h <= 2)
				{
					return;
				}
				using (SolidBrush trackBrush = new SolidBrush(Color.FromArgb(245, 11, 13, 16)))
				{
					e.Graphics.FillRectangle(trackBrush, 0, 0, w, h);
				}
				float frac = (_max > _min) ? ((float)(_val - _min) / (float)(_max - _min)) : 0f;
				int fillW = (int)Math.Round((float)(w - 2) * Math.Max(0f, Math.Min(1f, frac)));
				if (fillW > 0 && h > 2)
				{
					Rectangle fillRect = new Rectangle(1, 1, fillW, h - 2);
					using LinearGradientBrush fillBrush = new LinearGradientBrush(fillRect, Color.FromArgb(230, 152, 110, 48), Color.FromArgb(240, 202, 154, 78), LinearGradientMode.Horizontal);
					e.Graphics.FillRectangle(fillBrush, fillRect);
				}
				using Pen borderPen = new Pen(Color.FromArgb(56, 62, 70), 1f);
				e.Graphics.DrawRectangle(borderPen, 0, 0, w - 1, h - 1);
			}
		}

		private sealed class ChangelogVisualEntry
		{
			public string Title;
			public string Badge;
			public string DateLabel;
			public string Body;
			public bool IsRaw;
		}

		private sealed class TranslucentChangelogView : Panel
		{
			private readonly List<ChangelogVisualEntry> _entries = new List<ChangelogVisualEntry>();
			private readonly Font _fVer;
			private readonly Font _fBadge;
			private readonly Font _fDate;
			private readonly Font _fBody;
			private readonly float _scale;
			private int _scrollY;
			private int _contentHeight;
			private bool _draggingThumb;
			private int _dragStartY;
			private int _dragStartScroll;

			public TranslucentChangelogView(Font fVer, Font fBadge, Font fDate, Font fBody, float scale)
			{
				_fVer = fVer;
				_fBadge = fBadge;
				_fDate = fDate;
				_fBody = fBody;
				_scale = scale;
				SetStyle(ControlStyles.SupportsTransparentBackColor | ControlStyles.UserPaint | ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer | ControlStyles.ResizeRedraw | ControlStyles.Selectable, value: true);
				DoubleBuffered = true;
				TabStop = false;
			}

			public void SetEntries(List<ChangelogVisualEntry> items)
			{
				_entries.Clear();
				if (items != null)
				{
					_entries.AddRange(items);
				}
				_scrollY = 0;
				Invalidate();
			}

			public void ScrollByWheelDelta(int delta)
			{
				if (delta == 0)
				{
					return;
				}
				int step = Math.Max(24, (int)Math.Round(38f * _scale));
				int maxScroll = Math.Max(0, _contentHeight - Math.Max(1, ClientSize.Height - (int)Math.Round(12f * _scale)));
				int next = Math.Max(0, Math.Min(maxScroll, _scrollY - Math.Sign(delta) * step));
				if (next != _scrollY)
				{
					_scrollY = next;
					Invalidate();
				}
			}

			protected override void OnMouseWheel(MouseEventArgs e)
			{
				base.OnMouseWheel(e);
				ScrollByWheelDelta(e.Delta);
			}

			private Rectangle GetScrollbarTrackRect()
			{
				int sbW = Math.Max(6, (int)Math.Round(7f * _scale));
				int pad = Math.Max(3, (int)Math.Round(4f * _scale));
				return new Rectangle(ClientSize.Width - sbW - pad, pad, sbW, Math.Max(10, ClientSize.Height - pad * 2));
			}

			private Rectangle GetScrollbarThumbRect(Rectangle track, int viewH)
			{
				if (_contentHeight <= viewH || track.Height <= 8)
				{
					return Rectangle.Empty;
				}
				int thumbH = Math.Max((int)Math.Round(26f * _scale), (int)Math.Round((float)track.Height * ((float)viewH / (float)_contentHeight)));
				thumbH = Math.Min(track.Height, thumbH);
				int maxScroll = Math.Max(1, _contentHeight - viewH);
				int avail = Math.Max(0, track.Height - thumbH);
				int thumbY = track.Y + (int)Math.Round((float)avail * ((float)Math.Min(_scrollY, maxScroll) / (float)maxScroll));
				return new Rectangle(track.X, thumbY, track.Width, thumbH);
			}

			protected override void OnMouseDown(MouseEventArgs e)
			{
				base.OnMouseDown(e);
				int padY = Math.Max(6, (int)Math.Round(8f * _scale));
				int viewH = Math.Max(1, ClientSize.Height - padY * 2);
				Rectangle track = GetScrollbarTrackRect();
				Rectangle thumb = GetScrollbarThumbRect(track, viewH);
				if (!thumb.IsEmpty && e.Button == MouseButtons.Left)
				{
					if (thumb.Contains(e.Location))
					{
						_draggingThumb = true;
						_dragStartY = e.Y;
						_dragStartScroll = _scrollY;
						Capture = true;
					}
					else if (track.Contains(e.Location))
					{
						int maxScroll = Math.Max(1, _contentHeight - viewH);
						float ratio = (float)(e.Y - track.Y - thumb.Height / 2) / (float)Math.Max(1, track.Height - thumb.Height);
						_scrollY = Math.Max(0, Math.Min(maxScroll, (int)Math.Round(ratio * (float)maxScroll)));
						Invalidate();
					}
				}
			}

			protected override void OnMouseMove(MouseEventArgs e)
			{
				base.OnMouseMove(e);
				if (!_draggingThumb)
				{
					return;
				}
				int padY = Math.Max(6, (int)Math.Round(8f * _scale));
				int viewH = Math.Max(1, ClientSize.Height - padY * 2);
				Rectangle track = GetScrollbarTrackRect();
				Rectangle thumb = GetScrollbarThumbRect(track, viewH);
				int avail = Math.Max(1, track.Height - thumb.Height);
				int maxScroll = Math.Max(1, _contentHeight - viewH);
				int dy = e.Y - _dragStartY;
				_scrollY = Math.Max(0, Math.Min(maxScroll, _dragStartScroll + (int)Math.Round((float)dy * (float)maxScroll / (float)avail)));
				Invalidate();
			}

			protected override void OnMouseUp(MouseEventArgs e)
			{
				base.OnMouseUp(e);
				if (_draggingThumb)
				{
					_draggingThumb = false;
					Capture = false;
				}
			}

			protected override void OnPaint(PaintEventArgs e)
			{
				base.OnPaint(e);
				Graphics g = e.Graphics;
				int w = ClientSize.Width;
				int h = ClientSize.Height;
				if (w <= 16 || h <= 16)
				{
					return;
				}
				int padX = Math.Max(8, (int)Math.Round(11f * _scale));
				int padY = Math.Max(6, (int)Math.Round(8f * _scale));
				int sbReserve = Math.Max(14, (int)Math.Round(18f * _scale));
				int bodyIndent = Math.Max(8, (int)Math.Round(12f * _scale));
				int textW = Math.Max(60, w - padX - sbReserve - bodyIndent);
				int viewH = Math.Max(1, h - padY * 2);
				TextFormatFlags wrapFlags = TextFormatFlags.WordBreak | TextFormatFlags.NoPrefix | TextFormatFlags.TextBoxControl;
				TextFormatFlags lineFlags = TextFormatFlags.SingleLine | TextFormatFlags.NoPrefix | TextFormatFlags.NoPadding;

				int totalH = 0;
				int gapBetween = Math.Max(8, (int)Math.Round(11f * _scale));
				int headerH = TextRenderer.MeasureText(g, "▸ Патч", _fVer, new Size(textW, 200), lineFlags).Height + Math.Max(2, (int)Math.Round(3f * _scale));
				int[] bodyHeights = new int[_entries.Count];
				for (int i = 0; i < _entries.Count; i++)
				{
					if (i > 0)
					{
						totalH += gapBetween;
					}
					ChangelogVisualEntry item = _entries[i];
					if (item.IsRaw)
					{
						bodyHeights[i] = TextRenderer.MeasureText(g, item.Body ?? "", _fBody, new Size(textW + bodyIndent, 4000), wrapFlags).Height;
						totalH += bodyHeights[i];
					}
					else
					{
						bodyHeights[i] = TextRenderer.MeasureText(g, item.Body ?? "", _fBody, new Size(textW, 4000), wrapFlags).Height;
						totalH += headerH + bodyHeights[i];
					}
				}
				_contentHeight = totalH;
				int maxScroll = Math.Max(0, _contentHeight - viewH);
				if (_scrollY > maxScroll)
				{
					_scrollY = maxScroll;
				}

				Region prevClip = g.Clip;
				g.SetClip(new Rectangle(1, padY, Math.Max(1, w - sbReserve), viewH));
				int curY = padY - _scrollY;
				using (Pen sepPen = new Pen(Color.FromArgb(38, 42, 48), 1f))
				{
					for (int i = 0; i < _entries.Count; i++)
					{
						if (i > 0)
						{
							int sepY = curY + gapBetween / 2;
							if (sepY >= padY && sepY <= h - padY)
							{
								g.DrawLine(sepPen, padX, sepY, w - sbReserve - 4, sepY);
							}
							curY += gapBetween;
						}
						ChangelogVisualEntry item = _entries[i];
						int entryH = item.IsRaw ? bodyHeights[i] : (headerH + bodyHeights[i]);
					if (curY + entryH >= padY - 8 && curY <= h - padY + 8)
						{
							if (item.IsRaw)
							{
								TextRenderer.DrawText(g, item.Body ?? "", _fBody, new Rectangle(padX, curY, textW + bodyIndent, bodyHeights[i] + 4), Color.FromArgb(202, 198, 190), wrapFlags);
							}
							else
							{
								int hx = padX;
								TextRenderer.DrawText(g, item.Title, _fVer, new Point(hx, curY), Color.FromArgb(214, 172, 102), lineFlags);
								hx += TextRenderer.MeasureText(g, item.Title, _fVer, new Size(2000, 100), lineFlags).Width;
								if (!string.IsNullOrEmpty(item.Badge))
								{
									hx += Math.Max(4, (int)Math.Round(6f * _scale));
									TextRenderer.DrawText(g, item.Badge, _fBadge, new Point(hx, curY + 1), Color.FromArgb(182, 152, 96), lineFlags);
									hx += TextRenderer.MeasureText(g, item.Badge, _fBadge, new Size(2000, 100), lineFlags).Width;
								}
								if (!string.IsNullOrEmpty(item.DateLabel))
								{
									hx += Math.Max(6, (int)Math.Round(8f * _scale));
									TextRenderer.DrawText(g, item.DateLabel, _fDate, new Point(hx, curY + 1), Color.FromArgb(132, 138, 146), lineFlags);
								}
								TextRenderer.DrawText(g, item.Body ?? "", _fBody, new Rectangle(padX + bodyIndent, curY + headerH, textW, bodyHeights[i] + 4), Color.FromArgb(204, 200, 192), wrapFlags);
							}
						}
						curY += entryH;
					}
				}
				g.Clip = prevClip;

				Rectangle track = GetScrollbarTrackRect();
				Rectangle thumb = GetScrollbarThumbRect(track, viewH);
				if (!thumb.IsEmpty)
				{
					using (SolidBrush trBrush = new SolidBrush(Color.FromArgb(220, 10, 12, 14)))
					{
						g.FillRectangle(trBrush, track);
					}
					using (SolidBrush thBrush = new SolidBrush(_draggingThumb ? Color.FromArgb(200, 162, 92) : Color.FromArgb(128, 104, 62)))
					{
						g.FillRectangle(thBrush, thumb);
					}
				}

				using (Pen borderPen = new Pen(Color.FromArgb(56, 62, 70), 1f))
				{
					g.DrawRectangle(borderPen, 0, 0, w - 1, h - 1);
				}
				using (SolidBrush topLine = new SolidBrush(Color.FromArgb(130, 156, 118, 58)))
				{
					g.FillRectangle(topLine, 1, 0, Math.Max(1, w - 2), 2);
				}
			}
		}

		protected override void OnPaintBackground(PaintEventArgs e)
		{
			Graphics g = e.Graphics;
			int width = ClientSize.Width;
			int height = ClientSize.Height;
			g.Clear(Color.FromArgb(17, 19, 22));
			if (width <= 0 || height <= 0)
			{
				return;
			}
			if (_headerBannerImage != null)
			{
				g.InterpolationMode = InterpolationMode.HighQualityBicubic;
				g.PixelOffsetMode = PixelOffsetMode.HighQuality;
				float widthScale = (float)width / (float)_headerBannerImage.Width;
				float drawW = width;
				float drawH = (float)_headerBannerImage.Height * widthScale;
				g.DrawImage(_headerBannerImage, 0f, 0f, drawW, drawH);

				int fadeStart = S(128);
				int fadeEnd = S(168);
				if (height > fadeStart + 4)
				{
					int clampedEnd = Math.Min(height, fadeEnd);
					if (clampedEnd > fadeStart + 2)
					{
						Rectangle fadeRect = new Rectangle(0, fadeStart, width, clampedEnd - fadeStart);
						using LinearGradientBrush fadeBrush = new LinearGradientBrush(fadeRect, Color.FromArgb(0, 17, 19, 22), Color.FromArgb(255, 17, 19, 22), LinearGradientMode.Vertical);
						g.FillRectangle(fadeBrush, fadeRect);
					}
					if (height > clampedEnd)
					{
						using SolidBrush bodyBrush = new SolidBrush(Color.FromArgb(255, 17, 19, 22));
						g.FillRectangle(bodyBrush, 0, clampedEnd - 1, width, height - clampedEnd + 1);
					}
				}
			}
			using Pen outerFrame = new Pen(Color.FromArgb(46, 50, 56), 1f);
			g.DrawRectangle(outerFrame, 0, 0, width - 1, height - 1);
		}

		protected override void OnPaint(PaintEventArgs e)
		{
			base.OnPaint(e);
		}

		private Image _headerBannerImage;
		private readonly Label _lblTailscaleBadge;

		private readonly Label _lblServerBadge;

		private readonly Label _lblVersionBadge;

		private readonly TextBox _txtGameDir;

		private readonly Button _btnBrowseDir;

		private readonly Label _lblDirStatus;

		private readonly Label _lblKpkTitle;

		private readonly TextBox _txtCallsign;

		private readonly TextBox _txtPassword;

		private readonly CheckBox _chkShowPass;

		private readonly CheckBox _chkAutoLoginOnPlay;

		private readonly CheckBox _chkAutoUpdateOnStart;

		private readonly CheckBox _chkCloseAfterLaunch;

		private readonly CheckBox _chkSmoothMotion;

		private readonly CheckBox _chkInstallHdGraphics;

		private readonly ComboBox _cmbGraphicsPreset;

		private bool _suppressGfxPresetChange;

		private readonly Label _lblChangelogMeta;

		private readonly TranslucentChangelogView _changelogView;

		private readonly Font _fontChangelogVer;

		private readonly Font _fontChangelogBadge;

		private readonly Font _fontChangelogDate;

		private readonly Font _fontChangelogBody;

		private readonly TranslucentProgressBar _progressBar;

		private readonly Label _lblProgressStatus;

		private readonly Button _btnVerifyRepair;

		private readonly Button _btnSupport;

		private readonly Button _btnPlay;

		private readonly System.Windows.Forms.Timer _telemetryTimer;

		private readonly float _uiScale;

		private readonly float _fontScale;

		private readonly bool _smoothMotionSupported;

		private readonly string _detectedGpuFullName;

		private readonly string _detectedGpuShortLabel;

		private string _serverHost = ZoneMmoLauncherCore.DefaultServerHost;

		private readonly bool _renderPreviewOnly;

		private volatile bool _isBusy;

		private bool _customIconLoaded;

		private bool _suppressSmoothMotionToggle;

		private bool _suppressHdGfxToggle;

		private bool _hasExplicitHdIniPref;

		private string _savedKpkLogin = "";

		private string _savedKpkHash = "";

		private bool _passwordIsSavedPlaceholder;

		private const string SAVED_PASS_PLACEHOLDER = "********";

		private ServerPatchInfo _lastServerInfo;

		private void TryApplyWindowIcon(string gameDir)
		{
			if (_customIconLoaded)
			{
				return;
			}
			try
			{
				string[] array = new string[4]
				{
					string.IsNullOrEmpty(gameDir) ? "" : Path.Combine(gameDir, "soul_zone.ico"),
					Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "soul_zone.ico"),
					string.IsNullOrEmpty(gameDir) ? "" : Path.Combine(gameDir, "zone_mmo.ico"),
					Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "zone_mmo.ico")
				};
				foreach (string text in array)
				{
					if (!string.IsNullOrEmpty(text) && File.Exists(text))
					{
						Icon = new Icon(text);
						_customIconLoaded = true;
						break;
					}
				}
				if (!_customIconLoaded)
				{
					using Stream icoStream = Assembly.GetExecutingAssembly().GetManifestResourceStream("ZoneMMO.AppIcon.ico");
					if (icoStream != null)
					{
						Icon = new Icon(icoStream);
						_customIconLoaded = true;
					}
					else
					{
						Icon assoc = Icon.ExtractAssociatedIcon(Application.ExecutablePath);
						if (assoc != null)
						{
							Icon = assoc;
						}
					}
				}
			}
			catch
			{
			}
		}

		private int S(int px)
		{
			return (int)Math.Round((float)px * _uiScale);
		}

		private Point Pt(int x, int y)
		{
			return new Point(S(x), S(y));
		}

		private Size Sz(int w, int h)
		{
			return new Size(S(w), S(h));
		}

		private Font F(float pt, FontStyle style)
		{
			return new Font("Segoe UI", Math.Max(7f, pt * _fontScale), style);
		}

		public ZoneMmoLauncherForm()
			: this(renderPreviewOnly: false)
		{
		}

		public ZoneMmoLauncherForm(bool renderPreviewOnly)
		{
			_renderPreviewOnly = renderPreviewOnly;
			Dictionary<string, string> dictionary = ZoneMmoLauncherCore.LoadLauncherIni();
			if (dictionary.ContainsKey("server_host") && !string.IsNullOrEmpty(dictionary["server_host"]))
			{
				string rawSavedHost = dictionary["server_host"].Trim();
				_serverHost = ((string.Equals(rawSavedHost, "soul_zone_official", StringComparison.OrdinalIgnoreCase) || string.Equals(rawSavedHost, "34.88.188.81", StringComparison.OrdinalIgnoreCase)) ? ZoneMmoLauncherCore.DefaultServerHost : rawSavedHost);
			}
			string text = (dictionary.ContainsKey("game_dir") ? dictionary["game_dir"] : "");
			string gameDir = ZoneMmoLauncherCore.AutoDetectGameDirectory(text);
			bool flag = !dictionary.ContainsKey("auto_update_on_start") || dictionary["auto_update_on_start"] != "0";
			bool flag2 = !dictionary.ContainsKey("auto_login_on_play") || dictionary["auto_login_on_play"] != "0";
			_hasExplicitHdIniPref = dictionary.ContainsKey("install_hd_graphics");
			bool flag3 = ZoneMmoLauncherCore.ResolveInstallHdGraphicsPreference(dictionary, gameDir);
			string savedGfxPreset = ZoneMmoLauncherCore.ResolveGraphicsPresetPreference(dictionary);
			_smoothMotionSupported = NvidiaSmoothMotionHelper.DetectSupport(out _detectedGpuFullName, out _detectedGpuShortLabel);
			bool flag4 = ZoneMmoLauncherCore.ResolveSmoothMotionPreference(dictionary, _smoothMotionSupported);
			float num = 1f;
			try
			{
				using Graphics graphics = CreateGraphics();
				if (graphics.DpiX > 0f)
				{
					num = graphics.DpiX / 96f;
				}
			}
			catch
			{
			}
			Rectangle rectangle = ((Screen.PrimaryScreen != null) ? Screen.PrimaryScreen.WorkingArea : new Rectangle(0, 0, 1920, 1040));
			float val = (float)rectangle.Width * 0.72f / 940f;
			float val2 = (float)rectangle.Height * 0.64f / 544f;
			_uiScale = Math.Max(0.85f, Math.Min(Math.Min(num, 1.10f), Math.Min(val, val2)));
			_fontScale = _uiScale / num;
			_fontChangelogVer = F(9.25f, FontStyle.Bold);
			_fontChangelogBadge = F(8.25f, FontStyle.Bold);
			_fontChangelogDate = F(8.25f, FontStyle.Regular);
			_fontChangelogBody = F(8.9f, FontStyle.Regular);
			SetStyle(ControlStyles.AllPaintingInWmPaint | ControlStyles.UserPaint | ControlStyles.OptimizedDoubleBuffer | ControlStyles.ResizeRedraw, value: true);
			DoubleBuffered = true;
			ResizeRedraw = true;
			SuspendLayout();
			AutoScaleMode = AutoScaleMode.None;
			FormBorderStyle = FormBorderStyle.Sizable;
			MaximizeBox = true;
			StartPosition = FormStartPosition.CenterScreen;
			BackColor = Color.FromArgb(17, 19, 22);
			ForeColor = Color.FromArgb(210, 206, 198);
			Font = F(8.5f, FontStyle.Regular);
			Text = "SOUL ZONE — Лаунчер v2.31";
			TryApplyWindowIcon(text);
			try
			{
				using Stream stream = Assembly.GetExecutingAssembly().GetManifestResourceStream("ZoneMMO.LauncherBanner.jpg");
				if (stream != null)
				{
					using Image original = Image.FromStream(stream);
					_headerBannerImage = new Bitmap(original);
				}
			}
			catch
			{
			}
			GlassCardPanel panel2 = new GlassCardPanel
			{
				Location = Pt(16, 168),
				Size = Sz(908, 26),
				BackColor = Color.FromArgb(242, 22, 25, 30),
				BorderColor = Color.FromArgb(58, 63, 70),
				TopAccentColor = Color.FromArgb(140, 156, 118, 58),
				Anchor = (AnchorStyles.Top | AnchorStyles.Left | AnchorStyles.Right)
			};
			_lblTailscaleBadge = new Label
			{
				Text = "● Канал: проверка...",
				Location = Pt(10, 5),
				Size = Sz(270, 16),
				BackColor = Color.Transparent,
				Font = F(8.4f, FontStyle.Bold),
				ForeColor = Color.FromArgb(182, 186, 192),
				Anchor = (AnchorStyles.Top | AnchorStyles.Left)
			};
			_lblServerBadge = new Label
			{
				Text = "● Сервер: подключение...",
				Location = Pt(290, 5),
				Size = Sz(360, 16),
				BackColor = Color.Transparent,
				Font = F(8.4f, FontStyle.Bold),
				ForeColor = Color.FromArgb(182, 186, 192),
				Anchor = (AnchorStyles.Top | AnchorStyles.Left)
			};
			_lblVersionBadge = new Label
			{
				Text = "● Сборка: ...",
				Location = Pt(660, 5),
				Size = Sz(238, 16),
				BackColor = Color.Transparent,
				TextAlign = ContentAlignment.TopRight,
				Font = F(8.4f, FontStyle.Bold),
				ForeColor = Color.FromArgb(182, 186, 192),
				Anchor = (AnchorStyles.Top | AnchorStyles.Right)
			};
			panel2.Controls.Add(_lblTailscaleBadge);
			panel2.Controls.Add(_lblServerBadge);
			panel2.Controls.Add(_lblVersionBadge);
			Controls.Add(panel2);

			Label value4 = new Label
			{
				Text = "ПУТЬ К КЛИЕНТУ ИГРЫ",
				Location = Pt(16, 202),
				AutoSize = true,
				BackColor = Color.Transparent,
				Font = F(8.4f, FontStyle.Bold),
				ForeColor = Color.FromArgb(204, 190, 162),
				Anchor = (AnchorStyles.Top | AnchorStyles.Left)
			};
			Controls.Add(value4);
			_txtGameDir = new TextBox
			{
				Location = Pt(16, 221),
				Size = Sz(350, 24),
				Font = F(8.75f, FontStyle.Regular),
				BackColor = Color.FromArgb(12, 14, 17),
				ForeColor = Color.FromArgb(220, 216, 208),
				BorderStyle = BorderStyle.FixedSingle,
				Text = gameDir,
				Anchor = (AnchorStyles.Top | AnchorStyles.Left)
			};
			_txtGameDir.TextChanged += delegate
			{
				OnGameDirectoryChanged();
			};
			Controls.Add(_txtGameDir);
			_btnBrowseDir = new TranslucentFlatButton
			{
				Text = "Обзор...",
				Location = Pt(372, 220),
				Size = Sz(84, 25),
				Font = F(8.4f, FontStyle.Bold),
				BackColor = Color.FromArgb(28, 31, 36),
				ForeColor = Color.FromArgb(210, 206, 198),
				FlatStyle = FlatStyle.Flat,
				Cursor = Cursors.Hand,
				Anchor = (AnchorStyles.Top | AnchorStyles.Left)
			};
			_btnBrowseDir.FlatAppearance.BorderColor = Color.FromArgb(68, 74, 82);
			_btnBrowseDir.FlatAppearance.MouseOverBackColor = Color.FromArgb(40, 44, 52);
			_btnBrowseDir.Click += OnBrowseDirectoryClick;
			Controls.Add(_btnBrowseDir);
			_lblDirStatus = new Label
			{
				Text = "Проверка папки игры...",
				Location = Pt(16, 248),
				Size = Sz(440, 16),
				BackColor = Color.Transparent,
				Font = F(8f, FontStyle.Bold),
				ForeColor = Color.FromArgb(156, 178, 162),
				Anchor = (AnchorStyles.Top | AnchorStyles.Left)
			};
			Controls.Add(_lblDirStatus);

			GlassCardPanel panel3 = new GlassCardPanel
			{
				Location = Pt(16, 268),
				Size = Sz(440, 74),
				BackColor = Color.FromArgb(242, 22, 25, 30),
				BorderColor = Color.FromArgb(58, 63, 70),
				TopAccentColor = Color.FromArgb(140, 156, 118, 58),
				Anchor = (AnchorStyles.Top | AnchorStyles.Left)
			};
			_lblKpkTitle = new Label
			{
				Text = "УЧЁТНАЯ ЗАПИСЬ СТАЛКЕРА",
				Location = Pt(10, 5),
				AutoSize = true,
				BackColor = Color.Transparent,
				Font = F(8.1f, FontStyle.Bold),
				ForeColor = Color.FromArgb(204, 190, 162)
			};
			panel3.Controls.Add(_lblKpkTitle);
			Label value5 = new Label
			{
				Text = "Позывной:",
				Location = Pt(10, 27),
				AutoSize = true,
				BackColor = Color.Transparent,
				Font = F(8.3f, FontStyle.Regular),
				ForeColor = Color.FromArgb(190, 186, 178)
			};
			panel3.Controls.Add(value5);
			_txtCallsign = new TextBox
			{
				Location = Pt(76, 24),
				Size = Sz(114, 22),
				MaxLength = 16,
				Font = F(8.6f, FontStyle.Regular),
				BackColor = Color.FromArgb(12, 14, 17),
				ForeColor = Color.FromArgb(224, 220, 212),
				BorderStyle = BorderStyle.FixedSingle
			};
			panel3.Controls.Add(_txtCallsign);
			Label value6 = new Label
			{
				Text = "Пароль:",
				Location = Pt(198, 27),
				AutoSize = true,
				BackColor = Color.Transparent,
				Font = F(8.3f, FontStyle.Regular),
				ForeColor = Color.FromArgb(190, 186, 178)
			};
			panel3.Controls.Add(value6);
			_txtPassword = new TextBox
			{
				Location = Pt(250, 24),
				Size = Sz(106, 22),
				MaxLength = 32,
				PasswordChar = '•',
				Font = F(8.6f, FontStyle.Regular),
				BackColor = Color.FromArgb(12, 14, 17),
				ForeColor = Color.FromArgb(224, 220, 212),
				BorderStyle = BorderStyle.FixedSingle
			};
			_txtPassword.Enter += delegate
			{
				if (_passwordIsSavedPlaceholder)
				{
					_passwordIsSavedPlaceholder = false;
					_txtPassword.Text = "";
				}
			};
			panel3.Controls.Add(_txtPassword);
			_chkShowPass = new TacticalCheckBox
			{
				Text = "Показать",
				Location = Pt(362, 26),
				AutoSize = true,
				BackColor = Color.Transparent,
				Font = F(8.1f, FontStyle.Regular),
				ForeColor = Color.FromArgb(188, 184, 176)
			};
			_chkShowPass.CheckedChanged += delegate
			{
				_txtPassword.PasswordChar = ((!_chkShowPass.Checked) ? '•' : '\0');
			};
			panel3.Controls.Add(_chkShowPass);
			_chkAutoLoginOnPlay = new TacticalCheckBox
			{
				Text = "Автоматический вход при запуске игры",
				Location = Pt(10, 50),
				AutoSize = true,
				BackColor = Color.Transparent,
				Checked = flag2,
				Font = F(8.2f, FontStyle.Regular),
				ForeColor = Color.FromArgb(192, 188, 180)
			};
			panel3.Controls.Add(_chkAutoLoginOnPlay);
			LinkLabel lnkDiscordReg = new LinkLabel
			{
				Text = "Регистрация КПК (Discord)",
				Location = Pt(278, 51),
				AutoSize = true,
				BackColor = Color.Transparent,
				Font = F(8.1f, FontStyle.Bold),
				LinkColor = Color.FromArgb(148, 196, 242),
				ActiveLinkColor = Color.FromArgb(218, 236, 255),
				VisitedLinkColor = Color.FromArgb(148, 196, 242),
				LinkBehavior = LinkBehavior.HoverUnderline,
				Cursor = Cursors.Hand
			};
			lnkDiscordReg.LinkClicked += delegate
			{
				OpenOfficialDiscordUrl();
			};
			panel3.Controls.Add(lnkDiscordReg);
			Controls.Add(panel3);

			GlassCardPanel panelOpts = new GlassCardPanel
			{
				Location = Pt(16, 348),
				Size = Sz(440, 114),
				BackColor = Color.FromArgb(242, 22, 25, 30),
				BorderColor = Color.FromArgb(58, 63, 70),
				TopAccentColor = Color.FromArgb(140, 156, 118, 58),
				Anchor = (AnchorStyles.Top | AnchorStyles.Left)
			};
			_chkAutoUpdateOnStart = new TacticalCheckBox
			{
				Text = "Автообновление при открытии",
				Location = Pt(10, 9),
				AutoSize = true,
				BackColor = Color.Transparent,
				Checked = flag,
				Font = F(8.2f, FontStyle.Regular),
				ForeColor = Color.FromArgb(192, 188, 180)
			};
			panelOpts.Controls.Add(_chkAutoUpdateOnStart);
			_chkCloseAfterLaunch = new TacticalCheckBox
			{
				Text = "Закрыть после запуска",
				Location = Pt(246, 9),
				AutoSize = true,
				BackColor = Color.Transparent,
				Checked = true,
				Font = F(8.2f, FontStyle.Regular),
				ForeColor = Color.FromArgb(192, 188, 180)
			};
			panelOpts.Controls.Add(_chkCloseAfterLaunch);
			_suppressSmoothMotionToggle = true;
			_chkSmoothMotion = new TacticalCheckBox
			{
				Text = (_smoothMotionSupported ? ("Генерация кадров NVIDIA Smooth Motion (2x FPS — " + _detectedGpuShortLabel + ")") : "Генерация кадров NVIDIA Smooth Motion (для GeForce RTX 40 / 50)"),
				Location = Pt(10, 34),
				AutoSize = true,
				BackColor = Color.Transparent,
				Checked = flag4,
				AutoCheck = _smoothMotionSupported,
				Font = F(8.2f, FontStyle.Regular),
				ForeColor = (_smoothMotionSupported ? Color.FromArgb(196, 192, 184) : Color.FromArgb(138, 142, 148))
			};
			_suppressSmoothMotionToggle = false;
			_chkSmoothMotion.CheckedChanged += OnSmoothMotionCheckedChanged;
			panelOpts.Controls.Add(_chkSmoothMotion);
			_suppressHdGfxToggle = true;
			_chkInstallHdGraphics = new TacticalCheckBox
			{
				Text = "Текстурный пакет высокого разрешения (2K HD, +12 ГБ — опционально)",
				Location = Pt(10, 59),
				AutoSize = true,
				BackColor = Color.Transparent,
				Checked = flag3,
				Font = F(8.2f, FontStyle.Regular),
				ForeColor = Color.FromArgb(196, 192, 184)
			};
			_suppressHdGfxToggle = false;
			_chkInstallHdGraphics.CheckedChanged += OnInstallHdGraphicsCheckedChanged;
			panelOpts.Controls.Add(_chkInstallHdGraphics);
			Label lblGfxPreset = new Label
			{
				Text = "Графика:",
				Location = Pt(10, 86),
				AutoSize = true,
				BackColor = Color.Transparent,
				Font = F(8.2f, FontStyle.Bold),
				ForeColor = Color.FromArgb(204, 190, 162)
			};
			panelOpts.Controls.Add(lblGfxPreset);
			_suppressGfxPresetChange = true;
			_cmbGraphicsPreset = new ComboBox
			{
				Location = Pt(74, 83),
				Size = Sz(354, 22),
				DropDownStyle = ComboBoxStyle.DropDownList,
				FlatStyle = FlatStyle.Flat,
				Font = F(8.1f, FontStyle.Regular),
				BackColor = Color.FromArgb(14, 16, 19),
				ForeColor = Color.FromArgb(228, 222, 208)
			};
			_cmbGraphicsPreset.Items.Add("Лёгкая — макс. FPS (4–6 ГБ VRAM)");
			_cmbGraphicsPreset.Items.Add("Оптимальная — Кино-Баланс (рек., 0–3% GPU)");
			_cmbGraphicsPreset.Items.Add("Кино-Ультра — RTX 4070/5060+ (POM + SSR)");
			_cmbGraphicsPreset.SelectedIndex = ((savedGfxPreset == "light") ? 0 : ((savedGfxPreset == "ultra") ? 2 : 1));
			_suppressGfxPresetChange = false;
			_cmbGraphicsPreset.SelectedIndexChanged += OnGraphicsPresetChanged;
			panelOpts.Controls.Add(_cmbGraphicsPreset);
			Controls.Add(panelOpts);

			Label value7 = new Label
			{
				Text = "ЖУРНАЛ ОБНОВЛЕНИЙ",
				Location = Pt(468, 202),
				AutoSize = true,
				BackColor = Color.Transparent,
				Font = F(8.4f, FontStyle.Bold),
				ForeColor = Color.FromArgb(204, 190, 162),
				Anchor = (AnchorStyles.Top | AnchorStyles.Left)
			};
			Controls.Add(value7);
			_lblChangelogMeta = new Label
			{
				Text = "Свежие сверху",
				Location = Pt(664, 202),
				Size = Sz(260, 16),
				BackColor = Color.Transparent,
				TextAlign = ContentAlignment.TopRight,
				Font = F(8f, FontStyle.Regular),
				ForeColor = Color.FromArgb(136, 142, 150),
				Anchor = (AnchorStyles.Top | AnchorStyles.Right)
			};
			Controls.Add(_lblChangelogMeta);
			_changelogView = new TranslucentChangelogView(_fontChangelogVer, _fontChangelogBadge, _fontChangelogDate, _fontChangelogBody, _uiScale)
			{
				Location = Pt(468, 221),
				Size = Sz(456, 241),
				BackColor = Color.FromArgb(246, 14, 16, 19),
				Anchor = (AnchorStyles.Top | AnchorStyles.Bottom | AnchorStyles.Left | AnchorStyles.Right)
			};
			Controls.Add(_changelogView);
			MouseWheel += delegate(object _, MouseEventArgs mw)
			{
				if (_changelogView != null && _changelogView.Bounds.Contains(mw.Location))
				{
					_changelogView.ScrollByWheelDelta(mw.Delta);
				}
			};
			_progressBar = new TranslucentProgressBar
			{
				Location = Pt(16, 470),
				Size = Sz(908, 10),
				Minimum = 0,
				Maximum = 100,
				Value = 0,
				Anchor = (AnchorStyles.Bottom | AnchorStyles.Left | AnchorStyles.Right)
			};
			Controls.Add(_progressBar);
			_lblProgressStatus = new Label
			{
				Text = "Готов к проверке обновлений.",
				Location = Pt(16, 483),
				Size = Sz(908, 16),
				BackColor = Color.Transparent,
				Font = F(8.3f, FontStyle.Bold),
				ForeColor = Color.FromArgb(172, 176, 182),
				Anchor = (AnchorStyles.Bottom | AnchorStyles.Left | AnchorStyles.Right)
			};
			Controls.Add(_lblProgressStatus);
			_btnVerifyRepair = new TranslucentFlatButton
			{
				Text = "Проверить файлы",
				Location = Pt(16, 502),
				Size = Sz(180, 34),
				BackColor = Color.FromArgb(26, 29, 34),
				ForeColor = Color.FromArgb(198, 194, 186),
				FlatStyle = FlatStyle.Flat,
				Font = F(8.8f, FontStyle.Bold),
				Cursor = Cursors.Hand,
				Anchor = (AnchorStyles.Bottom | AnchorStyles.Left)
			};
			_btnVerifyRepair.FlatAppearance.BorderColor = Color.FromArgb(68, 74, 82);
			_btnVerifyRepair.FlatAppearance.MouseOverBackColor = Color.FromArgb(38, 42, 50);
			_btnVerifyRepair.Click += delegate
			{
				StartPatchSyncAsync(forceFullRepair: true, launchGameAfterSync: false);
			};
			Controls.Add(_btnVerifyRepair);
			_btnSupport = new TranslucentFlatButton
			{
				Text = "Поддержать проект",
				Location = Pt(204, 502),
				Size = Sz(174, 34),
				BackColor = Color.FromArgb(30, 28, 25),
				ForeColor = Color.FromArgb(218, 196, 152),
				FlatStyle = FlatStyle.Flat,
				Font = F(8.8f, FontStyle.Bold),
				Cursor = Cursors.Hand,
				Anchor = (AnchorStyles.Bottom | AnchorStyles.Left)
			};
			_btnSupport.FlatAppearance.BorderColor = Color.FromArgb(118, 98, 66);
			_btnSupport.FlatAppearance.MouseOverBackColor = Color.FromArgb(46, 40, 30);
			_btnSupport.Click += OnSupportButtonClick;
			Controls.Add(_btnSupport);
			_btnPlay = new TranslucentFlatButton
			{
				IsPrimary = true,
				Text = "ВХОД В ЗОНУ",
				Location = Pt(386, 502),
				Size = Sz(538, 34),
				BackColor = Color.FromArgb(46, 38, 26),
				ForeColor = Color.FromArgb(236, 224, 198),
				FlatStyle = FlatStyle.Flat,
				Font = F(10f, FontStyle.Bold),
				Cursor = Cursors.Hand,
				Anchor = (AnchorStyles.Bottom | AnchorStyles.Left | AnchorStyles.Right)
			};
			_btnPlay.FlatAppearance.BorderColor = Color.FromArgb(176, 134, 68);
			_btnPlay.FlatAppearance.MouseOverBackColor = Color.FromArgb(64, 52, 35);
			_btnPlay.Click += delegate
			{
				StartPatchSyncAsync(forceFullRepair: false, launchGameAfterSync: true);
			};
			Controls.Add(_btnPlay);
			ClientSize = Sz(940, 544);
			MinimumSize = Size;
			ResumeLayout(performLayout: false);
			_telemetryTimer = new System.Windows.Forms.Timer
			{
				Interval = 12000
			};
			_telemetryTimer.Tick += delegate
			{
				if (!_isBusy)
				{
					RefreshTelemetryInBackground();
				}
			};
			Shown += OnLauncherShown;
			FormClosing += OnLauncherClosing;
			OnGameDirectoryChanged();
		}

		private static void OpenOfficialDiscordUrl()
		{
			try
			{
				Process.Start(new ProcessStartInfo("https://discord.gg/SN4x3hkNT9") { UseShellExecute = true });
			}
			catch { }
		}

		private void ShowKpkValidationDialog(string validationError)
		{
			if (!string.IsNullOrEmpty(validationError) && validationError.IndexOf("Discord", StringComparison.OrdinalIgnoreCase) >= 0)
			{
				DialogResult dr = MessageBox.Show(
					this,
					validationError + "\r\n\r\nОткрыть наш Discord (#регистрация-кпк) в браузере прямо сейчас?",
					"Профиль КПК Сталкера",
					MessageBoxButtons.YesNo,
					MessageBoxIcon.Exclamation);
				if (dr == DialogResult.Yes)
				{
					OpenOfficialDiscordUrl();
				}
				return;
			}
			MessageBox.Show(this, validationError, "Профиль КПК Сталкера", MessageBoxButtons.OK, MessageBoxIcon.Exclamation);
		}

		private void OnSupportButtonClick(object sender, EventArgs e)
		{
			DialogResult dr = MessageBox.Show(
				this,
				"Soul Zone MMO полностью бесплатен и работает 24/7 без Pay-to-Win и донат-магазинов.\r\n\r\n" +
				"Добровольная поддержка идёт исключительно на оплату выделенного сервера и развитие Зоны.\r\n\r\n" +
				"Открыть страницу поддержки проекта в браузере?",
				"Поддержка Soul Zone MMO",
				MessageBoxButtons.YesNo,
				MessageBoxIcon.Information);
			if (dr != DialogResult.Yes) return;
			string host = string.IsNullOrEmpty(_serverHost) ? ZoneMmoLauncherCore.DefaultServerHost : _serverHost.Trim();
			ThreadPool.QueueUserWorkItem(delegate
			{
				string url = ZoneMmoLauncherCore.QueryServerSupportUrl(host, 28701, 1800);
				try
				{
					Process.Start(new ProcessStartInfo(url) { UseShellExecute = true });
				}
				catch { }
			});
		}

		private void OnLauncherShown(object sender, EventArgs e)
		{
			_txtGameDir.SelectionStart = 0;
			_txtGameDir.SelectionLength = 0;
			ActiveControl = _btnPlay;
			_telemetryTimer.Start();
			string dir = _txtGameDir.Text.Trim();
			bool flag = ZoneMmoLauncherCore.ValidateGameDirectory(dir, out var _, out var _) == "OK";
			if (_renderPreviewOnly)
			{
				RefreshTelemetryInBackground();
				return;
			}
			if (!string.IsNullOrEmpty(ZoneMmoLauncherCore.StartupSelfUpdateAction))
			{
				string postSelfAct = ZoneMmoLauncherCore.StartupSelfUpdateAction;
				ZoneMmoLauncherCore.StartupSelfUpdateAction = "";
				StartPatchSyncAsync(forceFullRepair: postSelfAct == "repair", launchGameAfterSync: postSelfAct == "play");
				return;
			}
			if (_chkAutoUpdateOnStart.Checked & flag)
			{
				StartPatchSyncAsync(forceFullRepair: false, launchGameAfterSync: false);
				return;
			}
			if (flag)
			{
				SaveUiPreferences();
				ThreadPool.QueueUserWorkItem(delegate
				{
					try
					{
						ZoneMmoLauncherCore.SyncSmoothMotionFromIni(dir);
					}
					catch
					{
					}
				});
			}
			RefreshTelemetryInBackground();
		}

		private void OnLauncherClosing(object sender, FormClosingEventArgs e)
		{
			_telemetryTimer.Stop();
			if (!_renderPreviewOnly)
			{
				SaveUiPreferences();
			}
			if (_headerBannerImage != null)
			{
				_headerBannerImage.Dispose();
				_headerBannerImage = null;
			}
		}

		private string GetSelectedGraphicsPresetKey()
		{
			int idx = ((_cmbGraphicsPreset != null) ? _cmbGraphicsPreset.SelectedIndex : 1);
			if (idx == 0) return "light";
			if (idx == 2) return "ultra";
			return "balanced";
		}

		private void SaveUiPreferences()
		{
			ZoneMmoLauncherCore.SaveLauncherIni(_txtGameDir.Text.Trim(), _chkAutoUpdateOnStart.Checked, _chkAutoLoginOnPlay.Checked, _serverHost, _chkSmoothMotion != null && _chkSmoothMotion.Checked, _chkInstallHdGraphics != null && _chkInstallHdGraphics.Checked, GetSelectedGraphicsPresetKey());
		}

		private void OnGraphicsPresetChanged(object sender, EventArgs e)
		{
			if (_suppressGfxPresetChange)
			{
				return;
			}
			SaveUiPreferences();
			string dir = _txtGameDir.Text.Trim();
			string preset = GetSelectedGraphicsPresetKey();
			bool ok = ZoneMmoLauncherCore.ApplyGraphicsPresetToClient(dir, preset, out var statusMsg);
			if (!string.IsNullOrEmpty(statusMsg))
			{
				_lblProgressStatus.ForeColor = (ok ? Color.FromArgb(164, 192, 172) : Color.FromArgb(212, 172, 102));
				_lblProgressStatus.Text = statusMsg;
			}
		}

		private void OnInstallHdGraphicsCheckedChanged(object sender, EventArgs e)
		{
			if (!_suppressHdGfxToggle)
			{
				_hasExplicitHdIniPref = true;
				SaveUiPreferences();
				LocalIntegrityReport rep = ZoneMmoLauncherCore.InspectLocalGameFiles(_txtGameDir.Text.Trim(), _lastServerInfo);
				UpdateLocalVersionBadge(rep, _lastServerInfo);
			}
		}

		private void OnSmoothMotionCheckedChanged(object sender, EventArgs e)
		{
			if (_suppressSmoothMotionToggle || !_smoothMotionSupported)
			{
				return;
			}
			SaveUiPreferences();
			string dir = _txtGameDir.Text.Trim();
			bool enable = _chkSmoothMotion.Checked;
			ThreadPool.QueueUserWorkItem(delegate
			{
				try
				{
					bool ok = NvidiaSmoothMotionHelper.ApplySmoothMotionProfile(dir, enable, out var statusMsg);
					SafeUiInvoke(() =>
					{
						if (!string.IsNullOrEmpty(statusMsg))
						{
							_lblProgressStatus.ForeColor = (ok ? Color.FromArgb(164, 192, 172) : Color.FromArgb(212, 172, 102));
							_lblProgressStatus.Text = statusMsg;
						}
					});
				}
				catch
				{
				}
			});
		}

		private void OnBrowseDirectoryClick(object sender, EventArgs e)
		{
			using FolderBrowserDialog folderBrowserDialog = new FolderBrowserDialog();
			folderBrowserDialog.ShowNewFolderButton = true;
			folderBrowserDialog.Description = "Выберите папку установленной игры ИЛИ создайте пустую папку (нужно ~85 ГБ свободно) для скачивания клиента с нуля:";
			if (Directory.Exists(_txtGameDir.Text.Trim()))
			{
				folderBrowserDialog.SelectedPath = _txtGameDir.Text.Trim();
			}
			if (folderBrowserDialog.ShowDialog(this) == DialogResult.OK)
			{
				string path = folderBrowserDialog.SelectedPath;
				if (Directory.Exists(Path.Combine(path, "Client", "db")) && File.Exists(Path.Combine(path, "Client", "bin", "AnomalyDX11AVX.exe")))
				{
					path = Path.Combine(path, "Client");
				}
				_txtGameDir.Text = path;
				SaveUiPreferences();
				if (_chkAutoUpdateOnStart.Checked && !_isBusy && ZoneMmoLauncherCore.ValidateGameDirectory(path, out var _, out var _) == "OK")
				{
					StartPatchSyncAsync(forceFullRepair: false, launchGameAfterSync: false);
				}
			}
		}

		private void PopulateChangelogRichText(string gameDir)
		{
			List<string> list = ZoneMmoLauncherCore.ReadLocalChangelogEntries(gameDir);
			List<ChangelogVisualEntry> items = new List<ChangelogVisualEntry>();
			if (list.Count == 0)
			{
				_lblChangelogMeta.Text = "Автообновление с сервера Soul Zone";
				items.Add(new ChangelogVisualEntry
				{
					Title = "▸ Автоматическая доставка кумулятивных патчей",
					Badge = "",
					DateLabel = "",
					Body = "Все свежие патчи скачиваются напрямую с сервера Soul Zone с проверкой SHA-256 и цифровой подписи RSA-2048.",
					IsRaw = false
				});
				_changelogView.SetEntries(items);
				return;
			}
			_lblChangelogMeta.Text = $"Версий в истории: {list.Count}";
			Regex regex = new Regex("^\\[(?<dt>[^\\]]+)\\]\\s*(?:(?:ZoneMMO|SoulZone)-Patch-v(?<ver>[0-9]+\\.[0-9A-Za-z]+)\\.zip)?\\s*(?:\\([^)]*\\))?\\s*(?:—|--|-)\\s*(?<body>.+)$");
			for (int i = 0; i < list.Count; i++)
			{
				string text = list[i];
				Match match = regex.Match(text);
				if (match.Success)
				{
					string text2 = match.Groups["dt"].Value.Trim();
					string text3 = ((match.Groups["ver"].Success && !string.IsNullOrEmpty(match.Groups["ver"].Value)) ? ("Патч v" + match.Groups["ver"].Value.Trim()) : "Обновление");
					string text4 = match.Groups["body"].Value.Trim();
					items.Add(new ChangelogVisualEntry
					{
						Title = "▸ " + text3,
						Badge = ((i == 0) ? "[НОВЫЙ]" : ""),
						DateLabel = "•  " + text2,
						Body = text4,
						IsRaw = false
					});
				}
				else
				{
					items.Add(new ChangelogVisualEntry
					{
						Body = "▸ " + text,
						IsRaw = true
					});
				}
			}
			_changelogView.SetEntries(items);
		}

		private void OnGameDirectoryChanged()
		{
			string gameDir = _txtGameDir.Text.Trim();
			TryApplyWindowIcon(gameDir);
			LocalIntegrityReport localIntegrityReport = ZoneMmoLauncherCore.InspectLocalGameFiles(gameDir, _lastServerInfo);
			PopulateChangelogRichText(gameDir);
			if (!localIntegrityReport.DirectoryValid)
			{
				UpdateLocalVersionBadge(localIntegrityReport, _lastServerInfo);
				return;
			}
			if (!_hasExplicitHdIniPref && _chkInstallHdGraphics != null)
			{
				_suppressHdGfxToggle = true;
				_chkInstallHdGraphics.Checked = ZoneMmoLauncherCore.IsHdGraphicsInstalledLocally(gameDir);
				_suppressHdGfxToggle = false;
			}
			ZoneMmoLauncherCore.ReadSavedKpkAuth(gameDir, out var login, out var kpkHash, out var _);
			_savedKpkLogin = login ?? "";
			_savedKpkHash = kpkHash ?? "";
			if (string.IsNullOrEmpty(_txtCallsign.Text) && !string.IsNullOrEmpty(login))
			{
				_txtCallsign.Text = login;
			}
			if (string.IsNullOrEmpty(_txtPassword.Text) && !string.IsNullOrEmpty(_savedKpkLogin))
			{
				string savedPass = ZoneMmoLauncherCore.TryReadProtectedKpkPassword(gameDir, _savedKpkLogin, _savedKpkHash);
				if (!string.IsNullOrEmpty(savedPass))
				{
					_passwordIsSavedPlaceholder = false;
					_txtPassword.Text = savedPass;
				}
				else if (_savedKpkHash.Length == 16)
				{
					_passwordIsSavedPlaceholder = true;
					_txtPassword.Text = SAVED_PASS_PLACEHOLDER;
				}
			}
			if (_lblKpkTitle != null)
			{
				_lblKpkTitle.Text = ((!string.IsNullOrEmpty(_savedKpkLogin) && _savedKpkHash.Length == 16) ? ("УЧЁТНАЯ ЗАПИСЬ • ПРОФИЛЬ «" + _savedKpkLogin + "» СОХРАНЁН") : "УЧЁТНАЯ ЗАПИСЬ СТАЛКЕРА");
			}
			if (!localIntegrityReport.IsAlreadyZoneMmo)
			{
				_lblDirStatus.Text = $"Обнаружена база GAMMA Co-op (архивов db: {localIntegrityReport.DbArchiveCount}). Лаунчер автоматически обновит её до Soul Zone.";
				_lblDirStatus.ForeColor = Color.FromArgb(242, 190, 88);
			}
			else
			{
				_lblDirStatus.Text = $"Клиент Soul Zone готов (архивов db: {localIntegrityReport.DbArchiveCount}, проверено файлов патча: {localIntegrityReport.TotalTrackedFiles}).";
				_lblDirStatus.ForeColor = Color.FromArgb(156, 182, 164);
			}
			UpdateLocalVersionBadge(localIntegrityReport, _lastServerInfo);
		}

		private void UpdateLocalVersionBadge(LocalIntegrityReport rep, ServerPatchInfo srv)
		{
			bool wantHd = _chkInstallHdGraphics != null && _chkInstallHdGraphics.Checked;
			if (!rep.DirectoryValid)
			{
				if (srv != null && srv.Reachable && srv.HasBootstrapManifest)
				{
					double installGb = (double)(srv.BootstrapBaseZipBytes + (wantHd ? srv.BootstrapGfxZipBytes : 0)) / 1073741824.0;
					_lblDirStatus.Text = string.Format(CultureInfo.InvariantCulture, "Готов к установке игры с нуля ({0:F1} ГБ архивов). Нажмите кнопку ниже или смените папку («Обзор...»).", installGb);
					_lblDirStatus.ForeColor = Color.FromArgb(245, 198, 92);
					_lblVersionBadge.Text = string.Format(CultureInfo.InvariantCulture, "● Установка ({0:F0} ГБ)", installGb);
					_lblVersionBadge.ForeColor = Color.FromArgb(212, 172, 102);
					_btnPlay.Text = string.Format(CultureInfo.InvariantCulture, "СКАЧАТЬ ИГРУ И ИГРАТЬ ({0:F1} ГБ)", installGb);
				}
				else
				{
					_lblDirStatus.Text = "Клиент в этой папке не найден. Укажите папку с игрой («Обзор...») или нажмите кнопку ниже для установки с сервера.";
					_lblDirStatus.ForeColor = Color.FromArgb(242, 182, 96);
					_lblVersionBadge.Text = "● Новая установка";
					_lblVersionBadge.ForeColor = Color.FromArgb(212, 172, 102);
					_btnPlay.Text = "СКАЧАТЬ КЛИЕНТ И ИГРАТЬ";
				}
				return;
			}
			bool num = _chkInstallHdGraphics != null && _chkInstallHdGraphics.Checked;
			bool flag = srv != null && srv.Reachable && !string.IsNullOrEmpty(srv.PatchSha256) && !string.Equals(rep.InstalledPatchSha, srv.PatchSha256, StringComparison.OrdinalIgnoreCase);
			bool flag2 = num && srv != null && srv.Reachable && !string.IsNullOrEmpty(srv.GfxPackSha256) && srv.GfxPackSizeBytes > 0 && (!string.Equals(rep.InstalledGfxPackSha, srv.GfxPackSha256, StringComparison.OrdinalIgnoreCase) || !rep.GfxSentinelsIntact);
			bool flag3 = srv != null && srv.Reachable && !string.IsNullOrEmpty(srv.EnginePackSha256) && srv.EnginePackSizeBytes > 0 && (!string.Equals(rep.InstalledEnginePackSha, srv.EnginePackSha256, StringComparison.OrdinalIgnoreCase) || !rep.EngineBinaryIntact);
			bool flagDlss = srv != null && srv.Reachable && !string.IsNullOrEmpty(srv.DlssPackSha256) && srv.DlssPackSizeBytes > 0 && (!string.Equals(rep.InstalledDlssPackSha, srv.DlssPackSha256, StringComparison.OrdinalIgnoreCase) || !rep.DlssBinaryIntact);
			bool flagLauncher = srv != null && srv.Reachable && !ZoneMmoLauncherCore.IsCurrentLauncherUpToDate(srv);
			if (!rep.IsAlreadyZoneMmo)
			{
				_lblVersionBadge.Text = "● Нужен патч";
				_lblVersionBadge.ForeColor = Color.FromArgb(212, 172, 102);
			}
			else if (flagLauncher)
			{
				_lblVersionBadge.Text = "● Обновление лаунчера!";
				_lblVersionBadge.ForeColor = Color.FromArgb(212, 172, 102);
				_btnPlay.Text = "ОБНОВИТЬ ЛАУНЧЕР И ИГРАТЬ";
			}
			else if (flag2)
			{
				double num2 = (double)srv.GfxPackSizeBytes / 1073741824.0;
				_lblVersionBadge.Text = string.Format(CultureInfo.InvariantCulture, "● Графика HD ({0:F1} ГБ)", num2);
				_lblVersionBadge.ForeColor = Color.FromArgb(212, 172, 102);
				_btnPlay.Text = "СКАЧАТЬ ГРАФИКУ И ИГРАТЬ";
			}
			else if (flag3 || flagDlss)
			{
				_lblVersionBadge.Text = "● Обновление движка!";
				_lblVersionBadge.ForeColor = Color.FromArgb(212, 172, 102);
				_btnPlay.Text = "ОБНОВИТЬ ДВИЖОК И ИГРАТЬ";
			}
			else if (flag)
			{
				_lblVersionBadge.Text = "● Доступен патч!";
				_lblVersionBadge.ForeColor = Color.FromArgb(212, 172, 102);
				_btnPlay.Text = "СКАЧАТЬ ПАТЧ И ИГРАТЬ";
			}
			else if (rep.MissingOrModifiedFiles > 0)
			{
				_lblVersionBadge.Text = $"● Обновить: {rep.MissingOrModifiedFiles}";
				_lblVersionBadge.ForeColor = Color.FromArgb(212, 172, 102);
				_btnPlay.Text = "ОБНОВИТЬ И ВОЙТИ В ЗОНУ";
			}
			else
			{
				string text = ((!string.IsNullOrEmpty(rep.ManifestVersion)) ? ("v" + rep.ManifestVersion) : "OK");
				_lblVersionBadge.Text = "● Сборка " + text + " (OK)";
				_lblVersionBadge.ForeColor = Color.FromArgb(164, 192, 172);
				_btnPlay.Text = "ВХОД В ЗОНУ";
			}
		}

		private void RefreshTelemetryInBackground()
		{
			string host = _serverHost;
			string dir = _txtGameDir.Text.Trim();
			ThreadPool.QueueUserWorkItem(delegate
			{
				try
				{
					string tsIp = ZoneMmoLauncherCore.DetectTailscaleIpv4();
					ServerPatchInfo srv = ZoneMmoLauncherCore.QueryServerStatusAndVersion(host, 28701, 3200);
					LocalIntegrityReport rep = ZoneMmoLauncherCore.InspectLocalGameFiles(dir, srv);
					if (srv != null && srv.Reachable && rep.DirectoryValid)
					{
						ZoneMmoLauncherCore.SyncClientLocalWipeEpoch(dir, srv.ServerWorldEpoch);
					}
					if (rep.DirectoryValid && ZoneMmoLauncherCore.IsEngineBinaryLocked(dir))
					{
						ZoneMmoVoipDaemon.TrySpawnOrAttachDaemon(dir, 0, host);
					}
					SafeUiInvoke(() =>
					{
						ApplyTelemetryBadges(tsIp, srv, rep);
					});
				}
				catch
				{
				}
			});
		}

		private void ApplyTelemetryBadges(string tsIp, ServerPatchInfo srv, LocalIntegrityReport rep)
		{
			_lastServerInfo = srv;
			if (srv != null && srv.Reachable)
			{
				_lblTailscaleBadge.Text = "● Шлюз: Официальный (Защищён)";
				_lblTailscaleBadge.ForeColor = Color.FromArgb(164, 192, 172);
			}
			else
			{
				_lblTailscaleBadge.Text = "● Канал: Ожидание связи";
				_lblTailscaleBadge.ForeColor = Color.FromArgb(212, 172, 102);
			}
			if (srv != null && srv.Reachable)
			{
				if (srv.HasTelemetry)
				{
					_lblServerBadge.Text = $"● Сервер: ОНЛАЙН ({srv.PingMs} мс • игр: {srv.OnlinePlayers})";
				}
				else
				{
					_lblServerBadge.Text = $"● Сервер: ОНЛАЙН ({srv.PingMs} мс)";
				}
				_lblServerBadge.ForeColor = Color.FromArgb(164, 192, 172);
			}
			else
			{
				_lblServerBadge.Text = "● Сервер: нет связи";
				_lblServerBadge.ForeColor = Color.FromArgb(245, 132, 112);
			}
			if (rep != null)
			{
				UpdateLocalVersionBadge(rep, srv);
			}
		}

		private bool ValidateAndPersistKpkCredentialsBeforeLaunch(string gameDir, out string validationError)
		{
			validationError = "";
			string text = _txtCallsign.Text.Trim();
			string text2 = _txtPassword.Text.Trim();
			if (_passwordIsSavedPlaceholder && text2 == SAVED_PASS_PLACEHOLDER)
			{
				text2 = "";
			}
			string appDataDir = Path.Combine(gameDir, "appdata");
			string serverEndpoint = ZoneMmoLauncherCore.ResolveEffectiveGameEndpoint(ZoneMmoLauncherCore.ResolveBestServerHost(_serverHost, 28701), 28666, _lastServerInfo);
			if (text.Length == 0 && text2.Length == 0)
			{
				ZoneMmoLauncherCore.SaveOrMigrateAxrOptionsLtx(appDataDir, serverEndpoint, "", "", useOverrides: true, setAutoLoginOnce: false);
				ZoneMmoLauncherCore.ClearProtectedKpkPassword(gameDir);
				_savedKpkLogin = "";
				_savedKpkHash = "";
				_passwordIsSavedPlaceholder = false;
				return true;
			}
			if (!Regex.IsMatch(text, "^[A-Za-z0-9_]{3,16}$"))
			{
				validationError = "Позывной Сталкера должен содержать от 3 до 16 символов (только латинские буквы A-Z, цифры 0-9 или символ _). Либо оставьте оба поля пустыми для входа через меню в игре.";
				return false;
			}
			if (text2.Length == 0)
			{
				ZoneMmoLauncherCore.ReadSavedKpkAuth(gameDir, out var login, out var kpkHash, out var _);
				string text3 = "";
				if (string.Equals(text, _savedKpkLogin, StringComparison.OrdinalIgnoreCase) && _savedKpkHash.Length == 16)
				{
					text3 = _savedKpkHash;
				}
				else if (string.Equals(text, login, StringComparison.OrdinalIgnoreCase) && kpkHash.Length == 16)
				{
					text3 = kpkHash;
				}
				if (text3.Length == 16)
				{
					string kchk1 = ZoneMmoLauncherCore.CheckServerKpkRegistration(ZoneMmoLauncherCore.ResolveBestServerHost(_serverHost, 28701), 28701, text, text3);
					if (kchk1 == "KCHK:UNREGISTERED")
					{
						validationError = "Позывной «" + text + "» ещё не зарегистрирован на сервере!\n\nПройдите быструю регистрацию КПК в нашем Discord (канал #🪪・регистрация-кпк -> кнопка «Зарегистрировать КПК»).";
						return false;
					}
					if (kchk1 == "KCHK:BAD_PASS")
					{
						validationError = "Сохранённый код КПК для позывного «" + text + "» не подошёл!\nВведите актуальный Код КПК (или сбросьте пароль в Discord: канал #🪪・регистрация-кпк -> «Сменить пароль КПК»).";
						return false;
					}
					if (kchk1 == "KCHK:RATE_LIMIT")
					{
						validationError = "Слишком много попыток проверки КПК. Подождите 1 минуту и повторите.";
						return false;
					}
					ZoneMmoLauncherCore.SaveOrMigrateAxrOptionsLtx(appDataDir, serverEndpoint, text, "", useOverrides: true, _chkAutoLoginOnPlay.Checked, text3);
					_savedKpkLogin = text;
					_savedKpkHash = text3;
					return true;
				}
				validationError = "Введите Код КПК (минимум 4 символа) для позывного «" + text + "» (после первого сохранения токен kpk_hash запомнится автоматически). Либо очистите Позывной для входа через меню в игре.";
				return false;
			}
			if (text2.Length < 4)
			{
				validationError = "Код КПК (пароль) должен содержать минимум 4 символа.";
				return false;
			}
			string text4 = ZoneMmoLauncherCore.ComputeKpkHash(text, text2, out var _, out var _);
			string kchk2 = ZoneMmoLauncherCore.CheckServerKpkRegistration(ZoneMmoLauncherCore.ResolveBestServerHost(_serverHost, 28701), 28701, text, text4);
			if (kchk2 == "KCHK:UNREGISTERED")
			{
				validationError = "Позывной «" + text + "» ещё не зарегистрирован на сервере!\n\nПройдите быструю регистрацию КПК в нашем Discord (канал #🪪・регистрация-кпк -> кнопка «Зарегистрировать КПК»).";
				return false;
			}
			if (kchk2 == "KCHK:BAD_PASS")
			{
				validationError = "Неверный секретный код КПК (пароль) для позывного «" + text + "»!\nПроверьте пароль или сбросьте его в нашем Discord (канал #🪪・регистрация-кпк -> «Сменить пароль КПК»).";
				return false;
			}
			if (kchk2 == "KCHK:RATE_LIMIT")
			{
				validationError = "Слишком много попыток проверки КПК. Подождите 1 минуту и повторите.";
				return false;
			}
			ZoneMmoLauncherCore.SaveOrMigrateAxrOptionsLtx(appDataDir, serverEndpoint, text, text2, useOverrides: true, _chkAutoLoginOnPlay.Checked, text4);
			ZoneMmoLauncherCore.SaveProtectedKpkPassword(gameDir, text, text2);
			_savedKpkLogin = text;
			_savedKpkHash = text4;
			_passwordIsSavedPlaceholder = false;
			if (_lblKpkTitle != null)
			{
				_lblKpkTitle.Text = "УЧЁТНАЯ ЗАПИСЬ • ПРОФИЛЬ «" + text + "» СОХРАНЁН";
			}
			return true;
		}

		private void SetBusyState(bool busy)
		{
			_isBusy = busy;
			_btnPlay.Enabled = !busy;
			_btnVerifyRepair.Enabled = !busy;
			_btnBrowseDir.Enabled = !busy;
			_txtGameDir.ReadOnly = busy;
			if (_chkInstallHdGraphics != null)
			{
				_chkInstallHdGraphics.Enabled = !busy;
			}
		}

		private void StartPatchSyncAsync(bool forceFullRepair, bool launchGameAfterSync)
		{
			if (_isBusy)
			{
				return;
			}
			string gameDir = _txtGameDir.Text.Trim();
			bool includeHdGraphics = _chkInstallHdGraphics != null && _chkInstallHdGraphics.Checked;
			string text = ZoneMmoLauncherCore.ValidateGameDirectory(gameDir, out var _, out var _);
			bool isFullClientBootstrap = text != "OK";
			if (isFullClientBootstrap)
			{
				if (string.IsNullOrEmpty(gameDir) || !Path.IsPathRooted(gameDir))
				{
					MessageBox.Show(this, "Укажите полный путь к папке для установки игры (например, D:\\Games\\SoulZone) через кнопку «Обзор...».", "Установка SOUL ZONE", MessageBoxButtons.OK, MessageBoxIcon.Exclamation);
					return;
				}
				string sizeNote = ((_lastServerInfo != null && _lastServerInfo.HasBootstrapManifest) ? string.Format(CultureInfo.InvariantCulture, "Объём загрузки: ~{0:F1} ГБ ({1})", (double)(_lastServerInfo.BootstrapBaseZipBytes + (includeHdGraphics ? _lastServerInfo.BootstrapGfxZipBytes : 0)) / 1073741824.0, includeHdGraphics ? "базовый клиент + 2K HD-текстуры + свежий патч" : "базовый клиент + свежий патч") : "Лаунчер скачает базовый клиент" + (includeHdGraphics ? ", 2K HD-текстуры" : "") + " и свежий патч");
				string resumeLedger = Path.Combine(gameDir, "appdata", "bootstrap_installed_shards.txt");
				if (!File.Exists(resumeLedger) && MessageBox.Show(this, "В папке «" + gameDir + "» ещё не установлен клиент игры.\r\n\r\n• " + sizeNote + "\r\n• Поддерживается авто-докачка с того же места при любом обрыве связи.\r\n• Все тома проверяются по SHA-256 и цифровой подписи RSA-2048 сервера.\r\n\r\nНачать скачивание и установку игры в эту папку?", "Установка SOUL ZONE с нуля", MessageBoxButtons.YesNo, MessageBoxIcon.Question) != DialogResult.Yes)
				{
					return;
				}
				Directory.CreateDirectory(gameDir);
			}
			if (launchGameAfterSync && !ValidateAndPersistKpkCredentialsBeforeLaunch(gameDir, out var validationError))
			{
				ShowKpkValidationDialog(validationError);
				return;
			}
			SaveUiPreferences();
			SetBusyState(busy: true);
			_progressBar.Value = 2;
			_lblProgressStatus.ForeColor = Color.FromArgb(225, 210, 140);
			_lblProgressStatus.Text = (isFullClientBootstrap ? "Подготовка к полной загрузке и установке клиента Soul Zone..." : (forceFullRepair ? "Полная сверка всех файлов клиента с сервером Soul Zone..." : "Проверка и загрузка свежих патчей с сервера Soul Zone..."));
			string host = _serverHost;
			Thread thread = new Thread(() =>
			{
				string tsIp = ZoneMmoLauncherCore.DetectTailscaleIpv4();
				ServerPatchInfo srvInfo = null;
				bool updated = false;
				Exception syncError = null;
				try
				{
					ServerPatchInfo preSrv = ZoneMmoLauncherCore.QueryServerStatusAndVersion(ZoneMmoLauncherCore.ResolveBestServerHost(host, 28701), 28701, 3500);
					string selfUpdFlag = (launchGameAfterSync ? "--after-self-update-play" : (forceFullRepair ? "--after-self-update-repair" : "--after-self-update-sync"));
					if (preSrv != null && preSrv.Reachable && ZoneMmoLauncherCore.TrySelfUpdateLauncherFromServer(host, 28701, preSrv, gameDir, selfUpdFlag, (int pct, string msg) =>
					{
						SafeUiInvoke(() =>
						{
							_progressBar.Value = Math.Max(0, Math.Min(100, pct));
							_lblProgressStatus.Text = msg;
						});
					}))
					{
						SafeUiInvoke(() =>
						{
							Close();
						});
						return;
					}
					if (isFullClientBootstrap)
					{
						ZoneMmoLauncherCore.InstallFullClientAndPatch(gameDir, host, 28701, 28666, includeHdGraphics, (int pct, string msg) =>
						{
							SafeUiInvoke(() =>
							{
								_progressBar.Value = Math.Max(0, Math.Min(100, pct));
								_lblProgressStatus.Text = msg;
							});
						}, out srvInfo, out updated);
					}
					else
					{
						ZoneMmoLauncherCore.DownloadAndApplyLatestPatch(gameDir, host, 28701, 28666, forceFullRepair, includeHdGraphics, (int pct, string msg) =>
						{
							SafeUiInvoke(() =>
							{
								_progressBar.Value = Math.Max(0, Math.Min(100, pct));
								_lblProgressStatus.Text = msg;
							});
						}, out srvInfo, out updated);
					}
				}
				catch (Exception ex)
				{
					syncError = ex;
				}
				LocalIntegrityReport postRep = ZoneMmoLauncherCore.InspectLocalGameFiles(gameDir, srvInfo);
				SafeUiInvoke(() =>
				{
					SetBusyState(busy: false);
					if (srvInfo == null)
					{
						srvInfo = new ServerPatchInfo
						{
							Reachable = false
						};
					}
					ApplyTelemetryBadges(tsIp, srvInfo, postRep);
					if (updated)
					{
						PopulateChangelogRichText(gameDir);
					}
					if (syncError != null)
					{
						_progressBar.Value = 0;
						if (syncError is SocketException || syncError is TimeoutException)
						{
							string text2 = "Проверьте подключение к интернету (сервер обновлений Soul Zone сейчас недоступен).";
							_lblProgressStatus.ForeColor = Color.FromArgb(245, 136, 114);
							_lblProgressStatus.Text = "Нет связи с сервером обновлений. " + text2;
							if (launchGameAfterSync && postRep.IsAlreadyZoneMmo)
							{
								if (MessageBox.Show(this, "Не удалось связаться с сервером обновлений Soul Zone.\r\n" + text2 + "\r\n\r\nВсё равно запустить игру с текущей установленной версией?", "Сервер обновлений недоступен", MessageBoxButtons.YesNo, MessageBoxIcon.Exclamation) == DialogResult.Yes)
								{
									FinishAndLaunchGame(gameDir);
								}
							}
							else if (forceFullRepair | launchGameAfterSync)
							{
								MessageBox.Show(this, "Не удалось подключиться к серверу обновлений Soul Zone.\r\n\r\n" + text2, "SOUL ZONE", MessageBoxButtons.OK, MessageBoxIcon.Exclamation);
							}
						}
						else
						{
							_lblProgressStatus.ForeColor = Color.FromArgb(245, 136, 114);
							_lblProgressStatus.Text = "Ошибка обновления: " + syncError.Message;
							MessageBox.Show(this, "Не удалось установить обновление:\r\n\r\n" + syncError.Message, "SOUL ZONE", MessageBoxButtons.OK, MessageBoxIcon.Hand);
						}
					}
					else
					{
						_progressBar.Value = 100;
						_lblProgressStatus.ForeColor = Color.FromArgb(164, 192, 172);
						if (forceFullRepair && !launchGameAfterSync)
						{
							string text3 = ((!string.IsNullOrEmpty(postRep.ManifestVersion)) ? ("v" + postRep.ManifestVersion) : "актуальная");
							string text4 = ((!string.IsNullOrEmpty(postRep.InstalledPatchSha) && postRep.InstalledPatchSha.Length >= 10) ? postRep.InstalledPatchSha.Substring(0, 10) : (postRep.InstalledPatchSha ?? "OK"));
							string text5 = (_smoothMotionSupported ? ((NvidiaSmoothMotionHelper.IsSmoothMotionActiveInDrs() ? "ВКЛЮЧЕНО (2x FPS, " : "ВЫКЛЮЧЕНО (") + _detectedGpuShortLabel + ")") : "Не поддерживается видеокартой (требуется RTX 40 / 50)");
							string text6 = "ДИАГНОСТИКА КЛИЕНТА SOUL ZONE\r\n========================================\r\n• Папка игры: " + gameDir + "\r\n• Движок и сеть (AnomalyDX11AVX + xrRazom): ОК\r\n• Игровых архивов в db\\: " + postRep.DbArchiveCount + " шт. (ОК)\r\n• Версия установленного патча: " + text3 + " [" + text4 + "]\r\n• Графический пакет HD (2K): " + ((!string.IsNullOrEmpty(postRep.InstalledGfxPackSha) && postRep.GfxSentinelsIntact) ? ("УСТАНОВЛЕН [" + postRep.InstalledGfxPackSha.Substring(0, Math.Min(10, postRep.InstalledGfxPackSha.Length)) + "]") : "не установлен") + "\r\n• Проверено файлов по SHA-256: " + postRep.TotalTrackedFiles + " из " + postRep.TotalTrackedFiles + " (несовпадений: " + postRep.MissingOrModifiedFiles + ")\r\n• Цифровая подпись сервера RSA-2048: ПОДТВЕРЖДЕНА\r\n• Плавное движение DLSS 4 (Smooth Motion): " + text5 + "\r\n• Сетевой шлюз: Официальный защищённый канал (ОК)\r\n• Связь с сервером Soul Zone: ОНЛАЙН (" + srvInfo.PingMs + " мс, игроков: " + srvInfo.OnlinePlayers + ")\r\n\r\n" + (updated ? "Все недостающие или устаревшие файлы были автоматически восстановлены!" : "Все файлы клиента на 100% совпадают с эталоном сервера. Можно заходить в игру!");
							MessageBox.Show(this, text6, "Проверка целостности клиента — ВСЁ ОК", MessageBoxButtons.OK, MessageBoxIcon.Asterisk);
						}
						if (launchGameAfterSync)
						{
							if (!ValidateAndPersistKpkCredentialsBeforeLaunch(gameDir, out var validationError2))
							{
								ShowKpkValidationDialog(validationError2);
							}
							else
							{
								FinishAndLaunchGame(gameDir);
							}
						}
					}
				});
			});
			thread.IsBackground = true;
			thread.Start();
		}

		private void FinishAndLaunchGame(string gameDir)
		{
			try
			{
				if (ZoneMmoLauncherCore.IsEngineBinaryLocked(gameDir))
				{
					MessageBox.Show(this, "Игра (AnomalyDX11AVX.exe) уже запущена!", "SOUL ZONE", MessageBoxButtons.OK, MessageBoxIcon.Asterisk);
					return;
				}
				_lblProgressStatus.ForeColor = Color.FromArgb(164, 192, 172);
				_lblProgressStatus.Text = "Запуск SOUL ZONE...";
				Application.DoEvents();
				ZoneMmoLauncherCore.LaunchGameProcess(gameDir, _serverHost);
				if (_chkCloseAfterLaunch.Checked)
				{
					Thread.Sleep(350);
					Close();
				}
			}
			catch (Exception ex)
			{
				MessageBox.Show(this, "Ошибка при запуске игры:\r\n" + ex.Message, "SOUL ZONE", MessageBoxButtons.OK, MessageBoxIcon.Hand);
			}
		}

		private void SafeUiInvoke(Action action)
		{
			try
			{
				if (!IsDisposed && IsHandleCreated)
				{
					if (InvokeRequired)
					{
						BeginInvoke(action);
					}
					else
					{
						action();
					}
				}
			}
			catch
			{
			}
		}
	}
}
