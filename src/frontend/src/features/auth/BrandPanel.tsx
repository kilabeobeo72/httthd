import { Icon } from '../../shared/ui/Icon';

export function BrandPanel() {
  return <aside className="brand-panel" aria-label="ABC Logistics">
    <div className="brand-panel__identity"><span className="brand-panel__mark"><Icon name="box" size={22}/></span><span>ABC Logistics</span></div>
    <div className="brand-panel__content">
      <div className="eyebrow"><span/> BUSINESS PLATFORM</div>
      <h1>Hệ thống Quản trị Kinh doanh Logistics</h1>
      <div className="brand-panel__features">
        <span><Icon name="file" size={17}/>Hợp đồng</span><span><Icon name="chart" size={17}/>Bảng giá</span>
        <span><Icon name="box" size={17}/>Sản lượng</span><span><Icon name="calculator" size={17}/>Bảng thanh toán</span>
      </div>
      <div className="flow-art" aria-hidden="true"><span/><span/><span/><span/></div>
    </div>
    <div className="brand-panel__footer"><span>© 2026 ABC Logistics</span><span><Icon name="shield" size={13}/> Enterprise secure</span></div>
  </aside>;
}
