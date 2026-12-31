using System;
using System.IO;
using System.Linq;
using System.Text;
partial class Hub {
 const int GoldHook=0x3e7f8, GoldFree=0x3feb2;
 static readonly byte[] GoldHeader=Encoding.ASCII.GetBytes("POKEMON_GLDAAUS");
 static readonly byte[] GoldSignature={0xcd,0xd9,0x30,0x47,0xcd,0xd9,0x30,0x4f,0x21,0xf5,0xd0,0x78,0x22,0x71,0xfa,0x16,0xd1,0x3d,0x20,0x66,0xfa,0xed,0xd0,0xfe,0xc9};
 static readonly byte[] GoldTemplate={0xfa,0xed,0xd0,0xfe,0xc9,0x28,0x31,0xcd,0xd9,0x30,0xfe,0xc8,0x30,0xf9,0xfe,0x64,0x30,0x0f,0xcd,0xd9,0x30,0xe6,0x0d,0xf6,0x02,0xcb,0x37,0xf6,0x0a,0x47,0x0e,0xaa,0xc9,0xcd,0xd9,0x30,0x47,0xcd,0xd9,0x30,0x4f,0x78,0xe6,0x2f,0xfe,0x2a,0x20,0x07,0x79,0xfe,0xaa,0x20,0x02,0xcb,0x88,0xc9,0xcd,0xd9,0x30,0x47,0xcd,0xd9,0x30,0x4f,0xc9};
 static bool GoldMatches(byte[] b){return b.Length==0x200000 && GoldHeader.SequenceEqual(b.Skip(0x134).Take(GoldHeader.Length)) && GoldSignature.SequenceEqual(b.Skip(GoldHook).Take(GoldSignature.Length));}
 static bool GoldSupported(string path){return String.Equals(Path.GetExtension(path),".gbc",StringComparison.OrdinalIgnoreCase)&&GoldMatches(File.ReadAllBytes(path));}
 static void ApplyGoldShiny(string path,int percentage){
  if(percentage<1||percentage>99)throw new ArgumentOutOfRangeException("percentage");
  var b=File.ReadAllBytes(path);if(!GoldMatches(b))throw new InvalidDataException("Esta edición de Pokémon Oro no es compatible con el ajuste shiny.");
  if(b.Skip(GoldFree).Take(GoldTemplate.Length).Any(x=>x!=0))throw new InvalidDataException("El espacio para el ajuste shiny ya está ocupado.");
  var code=(byte[])GoldTemplate.Clone();code[15]=(byte)(percentage*2);Array.Copy(code,0,b,GoldFree,code.Length);
  byte[] call={0xcd,0xb2,0x7e,0,0,0,0,0};Array.Copy(call,0,b,GoldHook,call.Length);
  int sum=0;for(int i=0;i<b.Length;i++)if(i!=0x14e&&i!=0x14f)sum=(sum+b[i])&65535;
  b[0x14e]=(byte)(sum>>8);b[0x14f]=(byte)sum;
  File.WriteAllBytes(path,b);
  var saved=File.ReadAllBytes(path);if(!code.SequenceEqual(saved.Skip(GoldFree).Take(code.Length))||!call.SequenceEqual(saved.Skip(GoldHook).Take(call.Length)))throw new IOException("No se pudo verificar el ajuste shiny de Pokémon Oro.");
 }
}
