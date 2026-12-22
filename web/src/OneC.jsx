import React,{useEffect,useState} from 'react'
import {Download} from 'lucide-react'
import writeExcelFile from 'write-excel-file/universal-single-thread'

const text=value=>({type:String,value:String(value??'')})
// Retail 2.3 expects names from 1C. A TOPAZ group and a tax ID are not substitutes.
const fillIn=()=>({...text(''),backgroundColor:'#FFF2CC'})
const numeric=(value,format='0.00')=>({type:Number,value:Number(value),format})
function sheet(sheet,widths,head,rows){
 return {sheet,columns:widths.map(width=>({width})),stickyRowsCount:1,
  data:[head.map(name=>({...text(name),fontWeight:'bold',backgroundColor:'#FDEADA'})),...rows]}
}

async function file(data,kind){
 const {bill,lines,products,station,name}=data
 const cards=kind==='products'
 const rows=cards
  ?sheet('Номенклатура',[40,24,22,32,28,18],['Наименование','Штрихкод','Единица измерения','Группа','Вид номенклатуры','Ставка НДС'],
   products.map(p=>[text(p.name),text(p.barcode),p.unit?text(p.unit):fillIn(),text(p.group),fillIn(),fillIn()]))
  :sheet('Товары',[24,16,16,40,18],['Штрихкод','Количество','Цена','Наименование','Сумма'],
   lines.map(p=>[text(p.barcode),numeric(p.qty,'0.000'),numeric(p.price),text(p.name),numeric(p.amount)]))
 const sheets=[rows]
 if(!cards){
  const info=[['АЗС',name],['Поставщик',bill.supplier],['Номер',bill.number],['Дата',bill.date.split('-').reverse().join('.')],
   ['Склад ТОПАЗа',bill.storage],['Вид цены закупки',bill.within?'С НДС':'Без НДС'],['Идентификатор','solo-'+station+'-bill-'+bill.id]]
  sheets.push(sheet('Сверка',[30,52,22,22],['Реквизит','Значение','',''],[
   ...info.map(row=>row.map(text)),[text('Итого с НДС'),numeric(bill.sum)],[],
   ['Штрихкод','Наименование','По цене закупки','Итого с НДС'].map(text),
   ...lines.map(p=>[text(p.barcode),text(p.name),numeric(p.amount),numeric(p.total)])
  ]))
 }
 const a=document.createElement('a')
 a.href=URL.createObjectURL(await writeExcelFile(sheets).toBlob())
 a.download='Solo-1C-'+station+'-'+(bill?'bill-'+bill.id+'-':'')+(cards?'products':'lines')+'.xlsx'
 a.click()
 setTimeout(()=>URL.revokeObjectURL(a.href),30000)
}

export default function OneC({id,api,Dialog,DataTable,close}){
 const url='/api/onec'+(id?'/'+id:'')
 const [data,set]=useState(null),[error,fail]=useState(''),[busy,lock]=useState(false)
 useEffect(()=>{
  let live=true
  api(url).then(d=>{if(live)set(d)}).catch(e=>{if(live)fail(e.message)})
  return ()=>{live=false}
 },[url])
 async function save(kind){
  if(kind==='bill'&&data.previous&&!confirm('Этот приход уже выгружали. Проверьте номер, дату и поставщика в 1С, чтобы не создать дубль. Скачать повторно?'))return
  lock(true);fail('')
  try{
   const fresh=await api(url,{kind,previous:data.previous,version:data.version})
   set(fresh)
   await file(fresh,kind)
  }catch(e){fail(e.message)}finally{lock(false)}
 }
 const bill=data?.bill,ready=data?.products.length>0&&!data.issues.length
 return <Dialog wide close={close} title={id?'Приход для 1С:Розницы 2.3':'Товары для 1С:Розницы 2.3'}>
 <div className="onec">
 {error&&<p role="alert">{error}</p>}
 {!data&&!error&&<p>Проверяем штрихкоды…</p>}
 {data&&<>
 <strong>{data.name}{bill&&' · № '+bill.number+' от '+bill.date.split('-').reverse().join('.')}</strong>
 {bill&&<p>{bill.supplier} · склад {bill.storage} · цены {bill.within?'с НДС':'без НДС'} · итого с НДС {Number(bill.sum).toLocaleString('ru-RU',{minimumFractionDigits:2})} ₽</p>}
 {bill&&!bill.confirmed&&<p className="note">Запись в ТОПАЗ пока не подтверждена. Перед загрузкой в 1С сверьте приход с документом поставщика.</p>}
 {data.issues.length>0?<div role="alert">Выгрузка приостановлена. Проверьте данные.<ul>{data.issues.map((v,i)=><li key={i}>{v}</li>)}</ul></div>:
 !ready?<p>Нет новых карточек, созданных при приёмке на этой АЗС.</p>:<>
 <p>{bill?'В файле номенклатуры все товары этой накладной без повторов.':'В файле все карточки, созданные при приёмке на этой АЗС, включая выгруженные ранее.'} Сначала проверьте по штрихкоду, какие карточки уже есть в 1С. Загружайте только новые.</p>
 <DataTable heads={['Штрихкод','Товар',...(bill?['Количество','Цена, ₽']:['Ед.'])]} rows={(bill?data.lines:data.products).map(p=>[p.barcode,p.name,...(bill?[p.qty.replace('.',','),p.price.replace('.',',')]:[p.unit||'—'])])}/>
 <p>Заполните жёлтые ячейки в Excel. Укажите вид номенклатуры и ставку НДС, проверьте единицы и группы по справочникам 1С. В разделе «НСИ → Сервис» выберите «Загрузка данных из файла Excel».</p>
 {bill&&<p>В разделе «Закупки» откройте «Поступление товаров». Используйте листы «Товары» и «Сверка» для заполнения и проверки документа. Если включён обмен с 1С, сначала проверьте очередь в настройках и исключите повторный ввод.</p>}
 {data.previous&&<p className="note">Строки прихода уже выгружали. Проверьте, есть ли документ в 1С.</p>}
 <div className="bill-actions">
 <button className="outlined" disabled={busy} onClick={()=>save('products')}><Download/>Номенклатура.xlsx</button>
 {bill&&<button className="primary" disabled={busy} onClick={()=>save('bill')}><Download/>Строки прихода.xlsx</button>}
 </div>
 <small>Загрузка в 1С вручную. Кабинет не проводит документы.</small>
 </>}
 </>}
 </div></Dialog>
}
