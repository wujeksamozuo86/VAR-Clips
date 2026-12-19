using static Art;

partial class MainForm{
 const string AuthorName="Krzysztof Musiał (OkiemTestera)";
 const string AuthorEmail="wujeksamozuo86@gmail.com";
 const string CreatedOn="13.12.2026";

 void InfoPage(){
  var pg=pages[InfoTab];
  var cover=new Pad{AccessibleName="VAR Clips, wersja "+AppVersion+" dla Windows x64"};
  cover.RenderArt=(g,z)=>{
   int P(int n)=>cover.Px(n);
   if(cover.Width<P(320)||cover.Height<P(96))return;
   DrawBanner(g,cover);
   using var title=Face(25,true);
   using var caption=Face(11);
   int y=cover.Height/2;
   Txt(g,"VAR Clips",title,new(P(24),y-P(42),P(235),P(50)),Amber);
   Txt(g,"Wersja "+AppVersion+"   •   Windows x64",caption,new(P(26),y+P(8),P(270),P(30)),Soft);
  };

  var intro=L("VAR Clips nagrywa gry i pulpit. Klip możesz zapisać skrótem klawiszowym lub automatycznie po wykryciu zdarzenia w grze. W bibliotece wytniesz zbędne fragmenty i wybierzesz, które ścieżki dźwięku zachować.",11);
  var details=new Pad(true);
  string[] names={"Autor","E-mail","Data powstania programu"};
  string[] values={AuthorName,AuthorEmail,CreatedOn};
  string[] icons={"author","mail","calendar"};
  for(int i=0;i<names.Length;i++){
   details.At(L(names[i],10,false,Muted),58,2+62*i,195,58);
   details.At(L(values[i],11,true,Color.White),258,2+62*i,i==1?-176:-20,58).AccessibleName=names[i]+" "+values[i];
  }
  details.RenderArt=(g,z)=>{
   using var edge=new Pen(Line);
   for(int i=0;i<icons.Length;i++){
    int y=details.Px(i*62);
    if(i>0)g.DrawLine(edge,details.Px(21),y,details.Width-details.Px(21),y);
    Glyph(g,icons[i],new(details.Px(22),y+details.Px(20),details.Px(22),details.Px(22)),Amber);
   }
  };
  var copy=details.At(B("Kopiuj e-mail",()=>{
   Clipboard.SetText(AuthorEmail);
   Message("Skopiowano adres e-mail autora.");
  },"copy"),-161,73,144,40);
  copy.AccessibleName="Kopiuj adres e-mail autora";

  var support=new Pad(true){BackColor=Mix(Slate,Green,.035f)};
  support.RenderArt=(g,z)=>Glyph(g,"heart",new(support.Px(21),support.Px(31),support.Px(24),support.Px(24)),Green);
  support.At(L("Wsparcie autora",11,true,Green),58,13,-16,28);
  support.At(L("Jeśli program Ci się podoba, możesz wesprzeć autora przelewem przez PayPal.",10),58,39,-17,32);

  pg.Arrange+=(w,h)=>{
   int top=Math.Min(Math.Min(268,w/3),Math.Max(145,h-408));
   pg.Place(cover,0,0,w,top);
   pg.Place(intro,8,top+9,w-16,82);
   pg.Place(details,0,top+102,w,186);
   pg.Place(support,0,top+304,w,86);
  };
  pg.Fit();
 }
}
