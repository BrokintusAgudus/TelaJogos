// O som acompanha a tela: TV em uso, som na TV; saiu da TV, volta para a saida de antes.
using System;
using System.Collections.Generic;
using System.Linq;
using System.Runtime.InteropServices;
using Microsoft.Win32;

static class Audio {
  [ComImport, Guid("BCDE0395-E52F-467C-8E3D-C4579291692E")] class Enumerador { }
  [ComImport, Guid("870AF99C-171D-4F9E-AF0D-E63DF40C2BC9")] class Politica { }
  [ComImport, Guid("A95664D2-9614-4F35-A746-DE8DB63617E6"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)] interface IEnumerador {
    [PreserveSig] int EnumAudioEndpoints(int fluxo, int estado, out IColecao c); [PreserveSig] int GetDefaultAudioEndpoint(int fluxo, int papel, out IAparelho a); }
  [ComImport, Guid("0BD7A1BE-7A1A-44DB-8397-CC5392387B5E"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)] interface IColecao { [PreserveSig] int GetCount(out uint n); [PreserveSig] int Item(uint i, out IAparelho a); }
  [ComImport, Guid("D666063F-1587-4E43-81F1-B948E807363F"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)] interface IAparelho {
    [PreserveSig] int Activate(ref Guid g, int c, IntPtr p, out IntPtr o); [PreserveSig] int OpenPropertyStore(int m, out IntPtr p); [PreserveSig] int GetId([MarshalAs(UnmanagedType.LPWStr)] out string id); [PreserveSig] int GetState(out int e); }
  // Interface interna do Windows (a mesma que os programas de trocar som usam). So a penultima funcao e chamada; as outras guardam lugar.
  [ComImport, Guid("F8679F50-850A-41CF-9C72-430F290290C8"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)] interface IPolitica {
    void a(); void b(); void c(); void d(); void e(); void f(); void g(); void h(); void i(); void j(); [PreserveSig] int SetDefaultEndpoint([MarshalAs(UnmanagedType.LPWStr)] string id, int papel); void k(); }

  static string Id(IAparelho a) { string s; return a.GetId(out s) == 0 ? s : null; }
  // Saidas de som ligadas agora: codigo -> nome.
  public static Dictionary<string, string> Ativas() {
    var r = new Dictionary<string, string>(); var e = (IEnumerador)new Enumerador(); IColecao c = null;
    try {
      uint n; if (e.EnumAudioEndpoints(0, 1, out c) != 0 || c.GetCount(out n) != 0) return r;
      for (uint i = 0; i < n; i++) { IAparelho a; if (c.Item(i, out a) != 0) continue; var id = Id(a); Marshal.ReleaseComObject(a); if (id != null) r[id] = Nome(id); }
    } finally { if (c != null) Marshal.ReleaseComObject(c); Marshal.ReleaseComObject(e); }
    return r;
  }
  public static string Nome(string id) {
    var k = @"HKEY_LOCAL_MACHINE\SOFTWARE\Microsoft\Windows\CurrentVersion\MMDevices\Audio\Render\" + id.Substring(id.LastIndexOf('.') + 1) + @"\Properties";
    return ((Registry.GetValue(k, "{a45c254e-df1c-4efd-8020-67d146a850e0},2", null) as string) ?? "").Trim();
  }
  public static string Padrao() {
    var e = (IEnumerador)new Enumerador(); IAparelho a = null;
    try { return e.GetDefaultAudioEndpoint(0, 1, out a) == 0 ? Id(a) : null; } finally { if (a != null) Marshal.ReleaseComObject(a); Marshal.ReleaseComObject(e); }
  }
  // Volume do Windows na saida em uso.
  [ComImport, Guid("5CDF2C82-841E-4546-9722-0CF74078229A"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)] interface IVolume {
    void a(); void b(); void c(); void d(); [PreserveSig] int SetNivel(float v, ref Guid g); void e(); [PreserveSig] int GetNivel(out float v); void f(); void g(); void h(); void i(); [PreserveSig] int SetMudo([MarshalAs(UnmanagedType.Bool)] bool m, ref Guid g); [PreserveSig] int GetMudo([MarshalAs(UnmanagedType.Bool)] out bool m); }
  static T NoVolume<T>(T sem, Func<IVolume, T> f) {
    IEnumerador e = null; IAparelho a = null; object o = null; try { e = (IEnumerador)new Enumerador(); if (e.GetDefaultAudioEndpoint(0, 1, out a) != 0) return sem; var g = typeof(IVolume).GUID; IntPtr p; if (a.Activate(ref g, 23, IntPtr.Zero, out p) != 0) return sem; o = Marshal.GetObjectForIUnknown(p); Marshal.Release(p); return f((IVolume)o); }
    catch (COMException) { return sem; } finally { foreach (var x in new[] { o, a, e }) if (x != null) Marshal.ReleaseComObject(x); }
  }
  public static int Volume() { return NoVolume(-1, v => { float n; return v.GetNivel(out n) == 0 ? (int)Math.Round(n * 100) : -1; }); } // -1 = sem saida de som
  public static bool Volume(int n) { return NoVolume(false, v => { var g = Guid.Empty; return v.SetNivel(Math.Max(0, Math.Min(100, n)) / 100f, ref g) == 0; }); }
  public static bool Mudo() { return NoVolume(false, v => { bool m; return v.GetMudo(out m) == 0 && m; }); }
  public static bool Mudo(bool m) { return NoVolume(false, v => { var g = Guid.Empty; return v.SetMudo(m, ref g) >= 0; }); }
  // Jogos, videos e musica. Chamadas de voz (Discord) usam outra escolha do Windows e ficam como estao.
  public static bool Usar(string id) {
    var p = (IPolitica)new Politica(); try { return p.SetDefaultEndpoint(id, 0) == 0 & p.SetDefaultEndpoint(id, 1) == 0; } finally { Marshal.ReleaseComObject(p); }
  }
}

class Som {
  readonly Func<Dictionary<string, string>> ativas; readonly Func<string> padrao; readonly Func<string, bool> usar; readonly Func<string, string> monitor; readonly Action<string> log;
  string tela, antes, tv, ultimo; int falta;
  const int ESPERA = 30; // a saida de som da TV demora alguns segundos para aparecer
  public Som(Func<Dictionary<string, string>> a, Func<string> p, Func<string, bool> u, Func<string, string> m, Action<string> l) { ativas = a; padrao = p; usar = u; monitor = m; log = l; }

  // Uma vez por segundo. Devolve um aviso para mostrar, ou null.
  public string Passo(string agora, bool ligado) {
    if (agora == null) return null;
    if (agora != tela) {
      if (tela == Tela.TV) { falta = 0; if (ligado && antes != null && ultimo == tv) falta = -ESPERA; else antes = null; } // se o usuario escolheu outra saida enquanto usava a TV, respeita
      tela = agora; if (agora == Tela.TV) { falta = ligado ? ESPERA : 0; tv = ultimo = null; }
    }
    if (!ligado) { falta = 0; antes = null; tv = null; return null; }
    if (falta > 0) { // indo para a TV
      falta--; var nome = monitor(Tela.TV); var a = ativas(); var id = string.IsNullOrEmpty(nome) ? null : a.Where(x => string.Equals(x.Value, nome.Trim(), StringComparison.OrdinalIgnoreCase)).Select(x => x.Key).FirstOrDefault();
      if (id == null) { if (falta > 0) return null; log("SOM: nao achei a saida de som da TV"); return "Não achei a saída de som d" + Tela.Frase(Tela.TV) + ". O som ficou onde estava."; }
      falta = 0; tv = id; var p = padrao(); if (p != id && antes == null) antes = p;
      bool ok = p == id || usar(id); ultimo = padrao(); log("SOM: na TV: " + (ok ? "ok" : "FALHOU")); return ok ? null : "Não consegui passar o som para " + Tela.Frase(Tela.TV) + ".";
    }
    if (falta < 0) { // saindo da TV: a saida de antes pode demorar a responder
      falta++; if (ativas().ContainsKey(antes)) { bool ok = padrao() == antes || usar(antes); log("SOM: de volta para " + Audio.Nome(antes) + ": " + (ok ? "ok" : "FALHOU")); falta = 0; antes = null; } else if (falta == 0) { log("SOM: a saida de antes nao esta ligada"); antes = null; }
      return null;
    }
    if (tela == Tela.TV && tv != null) { var p = padrao(); if (p != null && ativas().ContainsKey(tv)) ultimo = p; }
    return null;
  }
}
