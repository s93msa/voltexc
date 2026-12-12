OBS 
Infoga en ny kolumn mellan kommentarerna och första voltigören. Nya kolumnen ska ha bokstaven "m". 
På de rader som är lag: Skriv in lagnamn i kolumn m på.

Ändra ordning i excelarket på ekipagefliken så att tävlande på samma häst ligger i rätt ordning. Dvs den först voltigören på hästen måste ligga före den andra startande inom samma startlisteklass.

Tänk på att om en individuell voltigör startar i två olika klasser så måste man skapa 2 voltigörer eftersom en voltigör bara kan tillhöra en klass. 

Lägg till ScoreSheetId i kolumn D i kolumnnen klasser

Kopiera formeln från en gammal tävling I,J och K kolumnerna i voltigör fliken. Detta för att få ut vilken klass respektive voltigöt tävlar i som individuell. Dett är bra att veta om du vill ha olika färger på armbindlarna beroende på klass
Om det står "Visa klass" i K kolumnen visas klassen. Du kan skriva något annat där eller tömma den om du inte vill visa klassen. Det kan vara bra att ha dne avakriverad då formeln är tung och gör excelen långsam när man skapar/flyttar rader i tex ekipage 

Skriv in armbindlar i kolumn C i voltigör fliken.  

Kontrollera/ändra i web.config:
ContestId (1 = SM 2 = normal)
Trahasttavling (true/false) -> om true kolla HorsePointTraHastTavling. Denna används inte längre. Nu har vi speciella [ScoreSheetsId] för trähäst där a-protokollen inte är med 



Lägg till en nytt blad i excel som heter "startlistklasser". Lägg till vilja startlisteklasser som ska ha vilka klasser 



Kör C:\Users\magnus.sandberg\Documents\Visual Studio 2015\Projects\VoltigeClosedXML\mallar\import\Töm_databas_innan_import.sql i databasen för att rensa tidigare import

Vid trähäst får man själv skapa excelfilen som man importerar. Tips kan vara att skap en häst per inspring så att inspring 1 fpr text hasten "movie stilla" med ett id och nästa inspring får "movie stilla" med ett annat id. Då får man inspring 1 med först grund för alla sen kür för alla. 



OLD:

I DB: Gå in i StartListClassSteps och lägg upp rätt startlisteklasser

Ändra till rätt typ av tävling TeamSMCompetion, TeamOnedayCompetition, Trähast osv i metoden ImportTeams
Ändra till rätt typ av tävling TeamSMCompetion, TeamOnedayCompetition, Trähast osv i metoden ImportIndividuals

Ändra   StartListClassStepId = 19;            testNumber = 1; i respektive metod

 