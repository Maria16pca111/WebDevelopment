import { Component, effect, ElementRef, inject, OnDestroy, OnInit, ViewChild } from '@angular/core';
import { MemberServiceService } from '../../../core/services/member-service.service';
import { MessageService } from '../../../core/services/message.service';
import { DatePipe } from '@angular/common';
import { TimeAgoPipe } from '../../../core/pipes/time-ago.pipe';
import { FormsModule } from '@angular/forms';
import { PresenceService } from '../../../core/services/presence.service';
import { ActivatedRoute, Router } from '@angular/router';

@Component({
  selector: 'app-member-messages',
  imports: [DatePipe, TimeAgoPipe, FormsModule],
  templateUrl: './member-messages.component.html',
  styleUrl: './member-messages.component.css'
})
export class MemberMessagesComponent implements OnInit, OnDestroy {
  @ViewChild('messageEndRef') messageEndRef !: ElementRef
  private memberService = inject(MemberServiceService);
  protected messageService = inject(MessageService);
  protected presenceService = inject(PresenceService);
  protected route = inject(ActivatedRoute);
  protected messageContent = '';

  ngOnInit(): void {
    this.route.parent?.paramMap.subscribe({
      next: params => {
        const otherUserId = params.get('id');
        if(!otherUserId)
            throw new Error('Cannot connect to hub');
        this.messageService.createHubConnection(otherUserId);
        //this.loadMessage();
      }
    })
  }

  constructor()
  {
    effect(()=>{
      const currentMessages = this.messageService.messageThread();
      if(currentMessages.length > 0){
        this.scrollToBottom();
      }
    })
  }

  loadMessage(){
    const memberId = this.memberService.member()?.id;

    if(memberId){
      this.messageService.getMessageThread(memberId).subscribe(
        {
          next: messages => this.messageService.messageThread.set(messages.map(message => ({
            ...message, currentUserGender: message.senderId !== memberId
          }))),
          complete: ()=> this.scrollToBottom()
        }
      )
    }
  }
  sendMessage()
  {
    const recipientId = this.memberService.member()?.id;
    if(!recipientId)return;
    this.messageService.sendMessage(recipientId, this.messageContent)?.then(()=>{
      this.messageContent='';
    })
  }

  scrollToBottom()
  {
    setTimeout(()=> {
      if(this.messageEndRef){
      this.messageEndRef.nativeElement.scrollIntoView({behavior: 'smooth'});
    }
    })
  }

  ngOnDestroy(): void {
    this.messageService.stopHubConnection();
  }
}
