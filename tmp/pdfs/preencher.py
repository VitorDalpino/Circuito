from reportlab.platypus import SimpleDocTemplate, Paragraph, Spacer, Table, TableStyle, PageBreak
from reportlab.lib import colors
from reportlab.lib.styles import getSampleStyleSheet, ParagraphStyle
from reportlab.lib.enums import TA_LEFT
from reportlab.pdfbase import pdfmetrics
from reportlab.pdfbase.ttfonts import TTFont
from reportlab.lib.pagesizes import A4
from pypdf import PdfReader

pdfmetrics.registerFont(TTFont('Arial', 'C:/Windows/Fonts/arial.ttf'))
pdfmetrics.registerFont(TTFont('ArialBold', 'C:/Windows/Fonts/arialbd.ttf'))
pdfmetrics.registerFontFamily('Arial', normal='Arial', bold='ArialBold')
navy=colors.HexColor('#1e293b'); blue=colors.HexColor('#2563eb')
styles=getSampleStyleSheet()
styles.add(ParagraphStyle(name='BodyFill',fontName='Arial',fontSize=10.5,leading=15,textColor=navy,spaceAfter=10))
styles.add(ParagraphStyle(name='SectionFill',fontName='ArialBold',fontSize=12,leading=16,textColor=blue,spaceBefore=14,spaceAfter=7))
styles.add(ParagraphStyle(name='TitleFill',fontName='ArialBold',fontSize=18,leading=23,textColor=navy,spaceAfter=7))
styles.add(ParagraphStyle(name='SmallFill',fontName='Arial',fontSize=9,leading=12,textColor=navy))
def p(text,style='BodyFill'):return Paragraph(text,styles[style])
story=[]
story += [p('Documentação e Avaliação do Projeto','TitleFill'),p('Avaliação de Game Design | Trabalho em grupo | Unity 6','SmallFill'),Spacer(1,16)]
ident=Table([[p('<b>Identificação do grupo</b>')],[p('<b>Nome do jogo:</b> Mini Circuito - Interlagos')],[p('<b>Integrante 1:</b> Matheus da Silva Correa - RA 840088')],[p('<b>Integrante 2:</b> Vitor Mussi Dalpino - RA 839827')],[p('<b>Integrante 3:</b> Não se aplica (grupo com dois integrantes).')]],colWidths=[495])
ident.setStyle(TableStyle([('BACKGROUND',(0,0),(-1,-1),colors.HexColor('#f1f5f9')),('BOX',(0,0),(-1,-1),.5,colors.HexColor('#cbd5e1')),('LEFTPADDING',(0,0),(-1,-1),14),('TOPPADDING',(0,0),(-1,-1),5),('BOTTOMPADDING',(0,0),(-1,-1),2)]))
story += [ident,Spacer(1,16),p('1. Estrutura do documento','TitleFill')]
def section(title,points,text):
    story.append(p(title+' <font color="#64748b">| '+points+'</font>','SectionFill')); story.append(p(text))
section('1. Regras do jogo','1,0 ponto','O carro permanece bloqueado durante a contagem regressiva e só é liberado após o GO! O jogador deve passar pelos checkpoints na sequência correta para completar uma volta. Cruzar a chegada de ré ou sem completar os checkpoints não concede uma volta. As barreiras delimitam o circuito. Colidir com um barril provoca uma explosão e encerra a corrida. Recuperar o carro com R preserva o tempo e o progresso, sem conceder voltas extras.')
section('2. Objetivos','1,0 ponto','O objetivo principal é completar três voltas válidas para vencer a corrida. A quantidade de voltas é configurável no Inspector. Como objetivo adicional, o jogador busca o menor tempo e novos recordes de volta e de corrida. Ao vencer, o cronômetro para, o controle do carro é bloqueado e a tela de resultado apresenta os tempos de cada volta e os recordes.')
section('3. Desafios e obstáculos','1,0 ponto','A pista inspirada em Interlagos possui curvas fechadas, descidas e subidas, exigindo controle da direção, do freio e da velocidade. Barreiras, obstáculos e 12 barris explosivos dificultam o percurso. O jogador precisa equilibrar velocidade e segurança: dirigir mais rápido pode melhorar o tempo, mas aumenta o risco de colisões e de perder o controle do carro.')
story += [PageBreak(),p('1. Estrutura do documento (continuação)','TitleFill')]
section('4. UI do game - Página inicial','0,5 ponto','A cena MenuInicial possui os botões Jogar / Start, Como jogar e Sair. O menu apresenta as regras, o objetivo e os desafios. A opção Como jogar explica os controles e como vencer. Durante a corrida, o HUD mostra a volta atual e o total, a velocidade em km/h, o tempo da corrida, o tempo da volta atual, a última volta e a melhor volta. A tela de resultado permite reiniciar ou sair.')
section('5. Passagem de cena','0,5 ponto','A build inicia na cena MenuInicial. Ao clicar em Jogar / Start, o jogo carrega a cena MiniCircuito usando SceneManager.LoadSceneAsync. A cena de gameplay inicia automaticamente a contagem 3, 2, 1, GO! Após uma explosão, o botão Menu Inicial retorna à cena MenuInicial. Reiniciar na tela de resultado recarrega a cena da corrida e reposiciona o carro na largada.')
section('6. Mecânica básica','1,0 ponto','O jogo utiliza um carro 3D com Rigidbody e controle por forças físicas. W ou seta para cima acelera; S ou seta para baixo freia e depois permite dar ré; A/D ou setas laterais viram; Espaço freia; R recupera o carro no último checkpoint; Esc pausa ou continua. O ciclo consiste em largar, dirigir, superar os obstáculos, passar pelos checkpoints e completar as voltas. Uma explosão permite tentar novamente, restaurando o carro e os barris.')
story += [Spacer(1,370)]
def footer(c,d):
    c.setStrokeColor(colors.HexColor('#cbd5e1'));c.line(50,43,545,43);c.setFont('Arial',8);c.setFillColor(colors.HexColor('#64748b'));c.drawString(50,29,'Mini Circuito - Interlagos | Avaliação de Game Design');c.drawRightString(545,29,f'Página {d.page} de 2')
out='output/pdf/Documentacao-e-Avaliacao-Preenchida.pdf'
SimpleDocTemplate(out,pagesize=A4,rightMargin=50,leftMargin=50,topMargin=42,bottomMargin=55,title='Documentação e Avaliação - Mini Circuito Interlagos',author='Matheus da Silva Correa; Vitor Mussi Dalpino').build(story,onFirstPage=footer,onLaterPages=footer)
assert len(PdfReader(out).pages)==2
print(out)
