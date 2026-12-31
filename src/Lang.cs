using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Reflection;
using System.Text;
namespace Purifier4 {
    static class Lang {
        internal static int Index;
        internal static readonly string[] Codes={"en-US","tr-TR","de-DE","fr-FR","es-ES","it-IT","pt-BR","pl-PL","ru-RU","zh-CN","ja-JP","ko-KR"};
        internal static readonly string[] Names={"English","Türkçe","Deutsch","Français","Español","Italiano","Português","Polski","Русский","简体中文","日本語","한국어"};
        static readonly Dictionary<string,string[]> Table=new Dictionary<string,string[]>();
        static Lang(){
            using(var stream=Assembly.GetExecutingAssembly().GetManifestResourceStream("Strings.txt"))
            using(var input=new StreamReader(stream,Encoding.UTF8)){
                string line;
                while((line=input.ReadLine())!=null){
                    if(line.Length==0 || line.StartsWith("#"))continue;
                    var parts=line.Split(new char[] { '|' }, StringSplitOptions.None);
                    if(parts.Length!=Codes.Length+1 || Array.IndexOf(parts,"")>=0)throw new InvalidDataException(parts[0]);
                    Table.Add(parts[0],parts);
                }
            }
        }
        public static string T(string key){return Table[key][Index+1];}
        public static CultureInfo Culture {get{return CultureInfo.GetCultureInfo(Codes[Index]);}}
        // Cached device readings stay in Celsius. Format only at display time.
        public static string Temperature(double celsius){
            double shown=Store.Fahrenheit?celsius*9.0/5.0+32.0:celsius;
            return shown.ToString("0.0",Culture)+(Store.Fahrenheit?" °F":" °C");
        }
        public static string Number(double value,int i){
            if(i==0)return value.ToString("0.#",Culture)+" µg/m³";
            if(i==1)return Temperature(value);
            return Index==1?"%"+value.ToString("0",Culture):value.ToString("0",Culture)+"%";
        }
    }
}
