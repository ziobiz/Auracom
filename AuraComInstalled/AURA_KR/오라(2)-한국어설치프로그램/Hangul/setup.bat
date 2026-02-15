@if NOT EXIST "C:\Program Files\BR System\AuraCom 4.0\Image\logo.bmp" GOTO bye
@xcopy data\*.* "C:\Program Files\BR System\AuraCom 4.0" /s /y /q
:bye
